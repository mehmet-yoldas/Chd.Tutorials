using Chd.AutoUI.Attributes;
using Chd.Mapping.Abstractions;

namespace Chd.Pos.Core.DTOs;

[CreatePermission("Admin", "User")]
[UpdatePermission("Admin", "Editor")]
[DeletePermission("Admin", "Manager")]
[AutoCRUD(Title = "Customers", Icon = "users", Route = "/customers")]
[MapTo(typeof(Customer))]
public partial class CustomerDto
{
    [GridColumn(Order = 1, Width = 80)]
    [FormField(ReadOnly = true)]
    public int Id { get; set; }

    [GridColumn(Order = 2, Width = 150)]
    [FormField(Label = "First Name", Type = FieldType.Text, Required = true, MaxLength = 50, Order = 1)]
    public string FirstName { get; set; } = string.Empty;

    [GridColumn(Order = 3, Width = 150)]
    [FormField(Label = "Last Name", Type = FieldType.Text, Required = true, MaxLength = 50, Order = 2)]
    public string LastName { get; set; } = string.Empty;

    [GridColumn(Order = 4, Width = 200)]
    [FormField(Label = "Email", Type = FieldType.Email, MaxLength = 100, Order = 3)]
    public string? Email { get; set; }

    [GridColumn(Order = 5, Width = 130)]
    [FormField(Label = "Phone", Type = FieldType.Text, MaxLength = 20, Order = 4)]
    public string? Phone { get; set; }

    [GridColumn(Order = 6, Width = 250)]
    [FormField(Label = "Address", Type = FieldType.TextArea, MaxLength = 300, Order = 5)]
    public string? Address { get; set; }

    [GridColumn(Order = 7, Width = 120)]
    [FormField(Label = "Tax Number", Type = FieldType.Text, MaxLength = 20, Order = 6)]
    public string? TaxNumber { get; set; }
}
