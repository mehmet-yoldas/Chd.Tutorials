using Npgsql;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api")]
public class TablesController : ControllerBase
{
    private static readonly Table[] Tables =
    [
        new("user", "Users", ["id", "name", "email", "password", "description", "authentication_type_id", "actor"]),
        new("role", "Roles", ["id", "name", "description"]),
        new("application", "Applications", ["id", "name", "ip", "port", "description", "ticket_expiration_second"]),
        new("application_user_role", "User roles", ["id", "user_id", "role_id", "application_id"]),
        new("authentication_type", "Authentication types", ["id", "name"]),
    ];

    private readonly string _connectionString;

    public TablesController(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("MigratedConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:MigratedConnection is missing.");
    }

    [HttpGet("tables")]
    public IActionResult List()
    {
        return Ok(Tables.Select(table => new
        {
            table.Name,
            table.Title,
            columns = table.Columns.Select(column => new { name = column, key = column == "id" }),
        }));
    }

    [HttpGet("rows/{tableName}")]
    public IActionResult Rows(string tableName)
    {
        var table = Find(tableName);
        if (table == null)
            return NotFound();

        var columns = string.Join(", ", table.Columns.Select(Quote));
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {columns} FROM {Quote(table.Name)} ORDER BY {Quote("id")}";
        using var reader = command.ExecuteReader();
        var rows = new List<Dictionary<string, object?>>();
        while (reader.Read())
        {
            var row = new Dictionary<string, object?>();
            foreach (var column in table.Columns)
                row[column] = reader.IsDBNull(reader.GetOrdinal(column)) ? null : reader.GetValue(reader.GetOrdinal(column));
            rows.Add(row);
        }
        return Ok(rows);
    }

    [HttpPost("rows/{tableName}")]
    public IActionResult Insert(string tableName, [FromBody] Dictionary<string, string?> values)
    {
        var table = Find(tableName);
        if (table == null)
            return NotFound();

        var columns = table.Columns.Where(column => column != "id").ToArray();
        var names = string.Join(", ", columns.Select(Quote));
        var parameters = string.Join(", ", columns.Select(column => "@" + column));
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"INSERT INTO {Quote(table.Name)} ({names}) VALUES ({parameters}) RETURNING {Quote("id")}";
        Bind(command, columns, values);
        try
        {
            var id = command.ExecuteScalar();
            return Ok(new { id });
        }
        catch (PostgresException ex)
        {
            return BadRequest(ex.MessageText);
        }
    }

    [HttpPut("rows/{tableName}/{id:int}")]
    public IActionResult Update(string tableName, int id, [FromBody] Dictionary<string, string?> values)
    {
        var table = Find(tableName);
        if (table == null)
            return NotFound();

        var columns = table.Columns.Where(column => column != "id").ToArray();
        var set = string.Join(", ", columns.Select(column => $"{Quote(column)} = @{column}"));
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"UPDATE {Quote(table.Name)} SET {set} WHERE {Quote("id")} = @id";
        Bind(command, columns, values);
        command.Parameters.AddWithValue("id", id);
        try
        {
            if (command.ExecuteNonQuery() == 0)
                return NotFound();
            return Ok();
        }
        catch (PostgresException ex)
        {
            return BadRequest(ex.MessageText);
        }
    }

    [HttpDelete("rows/{tableName}/{id:int}")]
    public IActionResult Delete(string tableName, int id)
    {
        var table = Find(tableName);
        if (table == null)
            return NotFound();

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"DELETE FROM {Quote(table.Name)} WHERE {Quote("id")} = @id";
        command.Parameters.AddWithValue("id", id);
        try
        {
            if (command.ExecuteNonQuery() == 0)
                return NotFound();
            return Ok();
        }
        catch (PostgresException ex)
        {
            return Conflict(ex.MessageText);
        }
    }

    private static Table? Find(string name) => Tables.FirstOrDefault(table => table.Name == name);

    private static string Quote(string identifier) => "\"" + identifier + "\"";

    private static void Bind(NpgsqlCommand command, IEnumerable<string> columns, Dictionary<string, string?> values)
    {
        foreach (var column in columns)
        {
            values.TryGetValue(column, out var value);
            if (string.IsNullOrWhiteSpace(value))
            {
                command.Parameters.AddWithValue(column, DBNull.Value);
                continue;
            }
            if (column.EndsWith("_id") || column == "ticket_expiration_second")
                command.Parameters.AddWithValue(column, int.Parse(value));
            else
                command.Parameters.AddWithValue(column, value);
        }
    }

    private NpgsqlConnection Open()
    {
        var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private sealed record Table(string Name, string Title, string[] Columns);
}
