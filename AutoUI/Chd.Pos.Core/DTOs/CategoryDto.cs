using Chd.AutoUI.Attributes;
using Chd.Mapping.Abstractions;

namespace Chd.Pos.Core.DTOs;

[CreatePermission("Admin", "User")]
[UpdatePermission("Admin", "Editor")]
[DeletePermission("Admin", "Manager")]
[AutoCRUD(Title = "Categories", Icon = "folder", Route = "/categories")]
[MapTo(typeof(Category))]
public partial class CategoryDto
{
    [GridColumn(Order = 1, Width = 80)]
    [FormField(ReadOnly = true)]
    public int Id { get; set; }

    [GridColumn(Order = 2, Width = 200)]
    [FormField(Label = "Category Name", Type = FieldType.Text, Required = true, MaxLength = 100, Order = 1)]
    public string Name { get; set; } = string.Empty;

    [GridColumn(Order = 3, Width = 300)]
    [FormField(Label = "Description", Type = FieldType.TextArea, MaxLength = 500, Order = 2)]
    public string? Description { get; set; }

    [GridColumn(Order = 4, Width = 150)]
    [FormField(Label = "Parent Category", Type = FieldType.Dropdown, Order = 3, RelatedEntity = "categories")]
    public int? ParentCategoryId { get; set; }

    [GridColumn(Order = 5, Width = 150)]
    public string? ParentCategoryName { get; set; }
}
