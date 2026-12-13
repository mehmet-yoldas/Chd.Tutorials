using System.Reflection;
using System.Text.RegularExpressions;
using Chd.Identity.Asymmetric.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql;

[ApiController]
[Route("api")]
public class TablesController : ControllerBase
{
    private readonly ServiceAuthorizationDBContext _db;

    public TablesController(ServiceAuthorizationDBContext db) => _db = db;

    [HttpGet("tables")]
    public IActionResult List()
    {
        return Ok(Editable().Select(entity => new
        {
            name = entity.GetTableName(),
            title = Title(entity.ClrType.Name),
            columns = Columns(entity).Select(column => new { name = column.Name, key = column.Key }),
        }));
    }

    [HttpGet("rows/{tableName}")]
    public async Task<IActionResult> Rows(string tableName)
    {
        var entity = Find(tableName);
        if (entity == null)
            return NotFound();

        var columns = Columns(entity).ToList();
        var key = entity.FindPrimaryKey()!.Properties[0].PropertyInfo!;
        var items = await Load(entity);
        items.Sort((left, right) => Comparer<object>.Default.Compare(key.GetValue(left), key.GetValue(right)));
        var rows = items.Select(item =>
        {
            var row = new Dictionary<string, object?>();
            foreach (var column in columns)
                row[column.Name] = column.Property.PropertyInfo!.GetValue(item);
            return row;
        });
        return Ok(rows);
    }

    [HttpPost("rows/{tableName}")]
    public async Task<IActionResult> Insert(string tableName, [FromBody] Dictionary<string, string?> values)
    {
        var entity = Find(tableName);
        if (entity == null)
            return NotFound();

        var row = Activator.CreateInstance(entity.ClrType)!;
        try
        {
            await Apply(row, entity, values);
            _db.Add(row);
            await _db.SaveChangesAsync();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            return BadRequest(DbMessage(ex));
        }

        var id = entity.FindPrimaryKey()!.Properties[0].PropertyInfo!.GetValue(row);
        return Ok(new { id });
    }

    [HttpPut("rows/{tableName}/{id:int}")]
    public async Task<IActionResult> Update(string tableName, int id, [FromBody] Dictionary<string, string?> values)
    {
        var entity = Find(tableName);
        if (entity == null)
            return NotFound();

        var row = await _db.FindAsync(entity.ClrType, id);
        if (row == null)
            return NotFound();

        try
        {
            await Apply(row, entity, values);
            await _db.SaveChangesAsync();
            return Ok();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            return BadRequest(DbMessage(ex));
        }
    }

    [HttpDelete("rows/{tableName}/{id:int}")]
    public async Task<IActionResult> Delete(string tableName, int id)
    {
        var entity = Find(tableName);
        if (entity == null)
            return NotFound();

        var row = await _db.FindAsync(entity.ClrType, id);
        if (row == null)
            return NotFound();

        _db.Remove(row);
        try
        {
            await _db.SaveChangesAsync();
            return Ok();
        }
        catch (DbUpdateException ex)
        {
            return Conflict(DbMessage(ex));
        }
    }

    private IEnumerable<IEntityType> Editable()
        => _db.Model.GetEntityTypes()
            .Where(entity => entity.FindPrimaryKey()?.Properties.Count == 1 && entity.GetTableName() != null)
            .OrderBy(entity => entity.GetTableName());

    private IEntityType? Find(string tableName)
        => Editable().FirstOrDefault(entity => entity.GetTableName() == tableName);

    private static IEnumerable<Column> Columns(IEntityType entity)
    {
        var store = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
        foreach (var property in entity.GetProperties().OrderBy(property => property.PropertyInfo?.MetadataToken ?? int.MaxValue))
        {
            if (property.PropertyInfo == null)
                continue;
            var name = property.GetColumnName(store);
            if (name == null)
                continue;
            yield return new Column(name, property.IsPrimaryKey(), property);
        }
    }

    private async Task Apply(object row, IEntityType entity, Dictionary<string, string?> values)
    {
        foreach (var column in Columns(entity))
        {
            if (column.Key)
                continue;

            var foreignKey = column.Property.GetContainingForeignKeys().FirstOrDefault(key => key.Properties.Count == 1);
            var navigation = foreignKey?.DependentToPrincipal;
            if (navigation?.PropertyInfo != null && foreignKey != null)
            {
                var id = IntOrNull(values, column.Name);
                if (id == null)
                {
                    if (foreignKey.IsRequired)
                        throw new ArgumentException($"{column.Name} is required.");
                    navigation.PropertyInfo.SetValue(row, null);
                    continue;
                }

                var principal = await _db.FindAsync(navigation.TargetEntityType.ClrType, id.Value)
                    ?? throw new ArgumentException($"Unknown {column.Name}.");
                navigation.PropertyInfo.SetValue(row, principal);
                continue;
            }

            column.Property.PropertyInfo!.SetValue(row, ConvertValue(column.Property, values, column.Name));
        }
    }

    private async Task<List<object>> Load(IEntityType entity)
    {
        var set = typeof(DbContext).GetMethods()
            .Single(method => method.Name == nameof(DbContext.Set) && method.IsGenericMethod && method.GetParameters().Length == 0)
            .MakeGenericMethod(entity.ClrType)
            .Invoke(_db, null);
        var toList = typeof(EntityFrameworkQueryableExtensions).GetMethods()
            .Single(method => method.Name == nameof(EntityFrameworkQueryableExtensions.ToListAsync) && method.GetParameters().Length == 2);
        var task = (Task)toList.MakeGenericMethod(entity.ClrType).Invoke(null, [set, CancellationToken.None])!;
        await task;
        var result = (System.Collections.IEnumerable)task.GetType().GetProperty("Result")!.GetValue(task)!;
        return result.Cast<object>().ToList();
    }

    private static object? ConvertValue(IProperty property, Dictionary<string, string?> values, string column)
    {
        values.TryGetValue(column, out var value);
        var blank = string.IsNullOrWhiteSpace(value);
        var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
        if (type == typeof(string))
            return blank ? (property.IsNullable ? null : "") : value!.Trim();
        if (type == typeof(int))
        {
            if (blank)
            {
                if (property.IsNullable)
                    return null;
                throw new ArgumentException($"{column} is required.");
            }
            if (!int.TryParse(value, out var number))
                throw new ArgumentException($"{column} must be a number.");
            return number;
        }

        throw new ArgumentException($"{column} is not editable.");
    }

    private static int? IntOrNull(Dictionary<string, string?> values, string column)
    {
        values.TryGetValue(column, out var value);
        if (string.IsNullOrWhiteSpace(value))
            return null;
        if (!int.TryParse(value, out var number))
            throw new ArgumentException($"{column} must be a number.");
        return number;
    }

    private static string Title(string name)
        => Regex.Replace(name, "([a-z])([A-Z])", "$1 $2");

    private static string DbMessage(DbUpdateException ex)
        => ex.InnerException is PostgresException postgres ? postgres.MessageText : ex.GetBaseException().Message;

    private sealed record Column(string Name, bool Key, IProperty Property);
}
