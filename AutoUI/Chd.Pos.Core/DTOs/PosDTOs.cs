using Chd.AutoUI.Attributes;
using Chd.Mapping.Abstractions;
using Chd.Pos.Core.Entities;

namespace Chd.Pos.Core.DTOs;

[AutoCRUD(Title = "Products", Icon = "shopping-bag", Route = "/products", Description = "Manage your product inventory")]
[CreatePermission("Admin", "Manager")]
[UpdatePermission("Admin", "Editor")]
[DeletePermission("Admin")]
[MapTo(typeof(Product))]
public partial class ProductDto
{
    [GridColumn(Order = 1, Width = 80, Sortable = false)]
    [FormField(ReadOnly = true)]
    public int Id { get; set; }

    [GridColumn(Order = 2, Width = 200)]
    [FormField(Label = "Product Name", Type = FieldType.Text, Required = true, MaxLength = 100, Placeholder = "Enter product name", Order = 1)]
    public string Name { get; set; } = string.Empty;

    [GridColumn(Order = 3, Width = 300)]
    public string? Description { get; set; }

    [GridColumn(Order = 4, Width = 120)]
    public string? Barcode { get; set; }

    [GridColumn(Order = 5, Width = 100)]
    public string? SKU { get; set; }

    [GridColumn(Order = 6, Width = 120, Format = "currency")]
    [FormField(Label = "Price", Type = FieldType.Number, Required = true, Order = 5)]
    public decimal Price { get; set; }

    [GridColumn(Order = 7, Width = 120, Format = "currency")]
    public decimal? CostPrice { get; set; }

    [GridColumn(Order = 8, Width = 100)]
    [FormField(Label = "Stock Quantity", Type = FieldType.Number, Required = true, Order = 7)]
    public int StockQuantity { get; set; }

    [GridColumn(Order = 9, Width = 100)]
    public int? MinStockLevel { get; set; }

    [GridColumn(Order = 10, Width = 80)]
    public string? Unit { get; set; }

    // DROPDOWN EXAMPLE - Foreign key (auto-detected)
    [GridColumn(Order = 11, Width = 150)]
    [FormField(Label = "Category", Type = FieldType.Dropdown, Order = 10, RelatedEntity = "categories")]
    public int? CategoryId { get; set; }

    [GridColumn(Order = 12, Width = 150)]
    public string? CategoryName { get; set; }

    // DROPDOWN EXAMPLE - Foreign key for supplier (auto-detected)
    [GridColumn(Order = 13, Width = 150)]
    public int? SupplierId { get; set; }

    [GridColumn(Order = 14, Width = 150)]
    public string? SupplierName { get; set; }

    // RADIO EXAMPLE - Static options
    [GridColumn(Order = 15, Width = 120)]
    [FormField(Label = "Status", Type = FieldType.Radio, Required = true, Order = 12, 
        Options = new[] { "Active", "Inactive", "Discontinued" })]
    public string Status { get; set; } = "Active";

    // CHECKBOX EXAMPLES
    [GridColumn(Order = 16, Width = 100)]
    public bool IsFeatured { get; set; }

    [GridColumn(Order = 17, Width = 100)]
    public bool IsTaxable { get; set; } = true;

    [GridColumn(Order = 18, Width = 200)]
    public string? ImageUrl { get; set; }

    [GridColumn(Order = 20, Width = 180)]
    public string? Tags { get; set; }

    [GridColumn(Order = 19, Width = 150, Format = "datetime")]
    public DateTime? ExpiryDate { get; set; }

    [GridColumn(Order = 21, Width = 170, Format = "datetime")]
    public DateTime? ManufacturingDate { get; set; }

    [GridColumn(Order = 22, Width = 240)]
    [FormField(Label = "Long Description", Type = FieldType.RichTextEditor, Order = 19, EditorConfig = "basic")]
    public string? LongDescription { get; set; }

    [GridColumn(Order = 23, Width = 160)]
    [FormField(Label = "Label Tags", Type = FieldType.TagInput, Order = 20, AllowCustomTags = true, TagSuggestions = new[] { "New", "Featured", "Sale" })]
    public string? LabelTags { get; set; }

    [GridColumn(Order = 24, Width = 160)]
    [FormField(Label = "Gallery Image", Type = FieldType.ImagePreview, Order = 21, Accept = "image/*")]
    public string? GalleryImageUrl { get; set; }

    [GridColumn(Order = 25, Width = 180)]
    [FormField(Label = "Promotion Range", Type = FieldType.DateRangePicker, Order = 22, IsRange = true)]
    public string? PromotionRange { get; set; }

    [GridColumn(Order = 26, Width = 120)]
    [FormField(Label = "Display Color", Type = FieldType.ColorPicker, Order = 23, ColorFormat = "hex")]
    public string? DisplayColor { get; set; }

    [GridColumn(Order = 27, Width = 140)]
    [FormField(Label = "Related Product", Type = FieldType.Autocomplete, Order = 24, AutocompleteEndpoint = "/api/products", AutocompleteMinChars = 0)]
    public int? RelatedProductId { get; set; }

    [GridColumn(Order = 28, Width = 140)]
    [FormField(Label = "Category Tree", Type = FieldType.TreeSelect, Order = 25, TreeEntity = "categories")]
    public int? CategoryTreeId { get; set; }

    [GridColumn(Order = 29, Width = 180)]
    [FormField(Label = "Configuration Steps", Type = FieldType.Stepper, Order = 26)]
    public string? ConfigurationSteps { get; set; }
}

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

[AutoCRUD(Title = "Suppliers", Icon = "truck", Route = "/suppliers")]
[MapTo(typeof(Supplier))]
public partial class SupplierDto
{
    [GridColumn(Order = 1, Width = 80)]
    [FormField(ReadOnly = true)]
    public int Id { get; set; }

    [GridColumn(Order = 2, Width = 200)]
    [FormField(Label = "Company Name", Type = FieldType.Text, Required = true, MaxLength = 100, Order = 1)]
    public string Name { get; set; } = string.Empty;

    [GridColumn(Order = 3, Width = 150)]
    [FormField(Label = "Contact Person", Type = FieldType.Text, MaxLength = 100, Order = 2)]
    public string? ContactPerson { get; set; }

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
