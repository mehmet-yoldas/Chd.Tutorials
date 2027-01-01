# Chd.AutoUI Reference

Detailed reference for [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI/). The package README covers installation and the main usage.

[![NuGet](https://img.shields.io/nuget/v/Chd.AutoUI.svg)](https://www.nuget.org/packages/Chd.AutoUI/)
[![Downloads](https://img.shields.io/nuget/dt/Chd.AutoUI.svg)](https://www.nuget.org/packages/Chd.AutoUI/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![npm](https://img.shields.io/npm/v/qp-auto-ui-react.svg)](https://www.npmjs.com/package/qp-auto-ui-react)

Define your UI once in C#. Let the library handle the rest.

---

## Table of Contents

- [About](#-about)
- [Features](#features)
- [Installation](#-installation)
- [How It Works](#how-it-works)
- [Quick Start](#-quick-start-1)
  - [1. Annotate Your DTO](#1-annotate-your-dto)
  - [2. Implement IUserTokenProvider](#2-implement-iusertokenprovider)
  - [3. Configure Program.cs](#aspnet-core-integration-recommended)
- [Permission Management](#permission-management)
  - [Defining Permissions in C#](#defining-permissions-in-c)
  - [What the Metadata Looks Like](#what-the-metadata-looks-like)
  - [Consuming Permissions in React](#consuming-permissions-in-react)
- [Exposed Endpoints](#exposed-endpoints)
- [Attribute Reference](#attribute-reference)
  - [AutoCRUD](#autocrud)
  - [GridColumn](#gridcolumn)
  - [FormField](#formfield)
  - [Field Types](#field-types)
  - [Permission Attributes](#permission-attributes)
- [JSON Metadata Format](#json-metadata-format)
- [Architecture Overview](#how-it-works)
- [Advanced Usage](#advanced-usage)
- [Roadmap](#roadmap)
- [Related Projects](#-related-projects)

---

## 🧐 About

Chd packages are easy to use. **Chd.AutoUI** is a .NET library that generates UI metadata from C# attributes on your DTOs. You annotate your classes with `[AutoCRUD]`, `[GridColumn]`, and `[FormField]`, and the library exposes that information as a JSON endpoint. Any frontend that can consume a REST API can use that metadata to render forms, grids, and validation rules without you writing them manually.

You define the UI once in C# and render it in any frontend. When a field changes on the backend, the UI reflects it automatically on the next request — no JavaScript to update, no configuration files to maintain.

---

## Features

- Attribute-driven: `[AutoCRUD]`, `[GridColumn]`, `[FormField]`
- 18 field types: text, number, date and time, dropdown, multiselect, radio, file, tag input, autocomplete, rich text editor, image preview, tree select, color picker, date range picker, stepper
- Role-based permissions via `[CreatePermission]`, `[UpdatePermission]`, `[DeletePermission]`
- Auto-detection of foreign key relationships for dropdown fields (e.g. `CategoryId` → `categories` endpoint)
- Built-in JWT login endpoint — implement one interface, get a working login flow
- Metadata and identity endpoints registered automatically in a single `UseAutoUI<T>` call
- No code generation, no build steps — uses reflection at runtime
- Works with any frontend framework (React, Vue, Angular, Blazor)

---

## 📦 Installation

### NuGet Package

Install Chd.AutoUI into the ASP.NET Core project that exposes the metadata.

```bash
dotnet add package Chd.AutoUI --version 10.1.1
```

### React

For the React components: `npm install qp-auto-ui-react` ([npm](https://www.npmjs.com/package/qp-auto-ui-react))

### 🚀 Quick Start

Call `UseAutoUI<TProvider>` instead of `builder.Build()`. The assembly argument is the assembly that contains the `[AutoCRUD]` classes.

```csharp
// Program.cs
using Chd.AutoUI.Extensions;
using YourNamespace.DTOs;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();

var app = builder.UseAutoUI<AppUserTokenProvider>(typeof(ProductDto).Assembly);

app.MapControllers();
app.Run();
```

**Result:**
- ✅ `GET /api/metadata` - Lists all entities
- ✅ `GET /api/metadata/ProductDto` - Returns ProductDto metadata
- ✅ Automatic scanning of all `[AutoCRUD]` decorated classes

---

## How It Works

The attributes on the DTO are read with reflection when a metadata endpoint is called, and the result is returned as JSON.

```
┌─────────────────────────────────────────────────────┐
│  Your C# DTO                                        │
│  [AutoCRUD] [GridColumn] [FormField] [Permissions]  │
└───────────────────────┬─────────────────────────────┘
                        │  reflection at runtime
                        ▼
┌─────────────────────────────────────────────────────┐
│  MetadataGenerator                                  │
│  ScanAssemblyForEntities() / GenerateMetadata()     │
└───────────────────────┬─────────────────────────────┘
                        │  JSON
                        ▼
┌─────────────────────────────────────────────────────┐
│  REST Endpoints (auto-registered)                   │
│  GET /api/metadata                                  │
│  GET /api/metadata/{entityName}                     │
└───────────────────────┬─────────────────────────────┘
                        │  consumed by frontend
                        ▼
┌─────────────────────────────────────────────────────┐
│  Frontend (React / Vue / Angular / Blazor)          │
│  DynamicGrid  DynamicForm  Permission-aware UI      │
└─────────────────────────────────────────────────────┘
```

---

## 🚀 Quick Start

### 1. Annotate Your DTO

`[AutoCRUD]` includes the class in the metadata. `[GridColumn]` and `[FormField]` describe how each property appears in the grid and the form.

```csharp
using Chd.AutoUI.Attributes;

[AutoCRUD(Title = "Products", Icon = "shopping-bag", Route = "/products", Description = "Manage your product catalog")]
[CreatePermission("Admin", "Manager")]
[UpdatePermission("Admin", "Editor")]
[DeletePermission("Admin")]
public class ProductDto
{
    // Read-only field shown in grid but not editable in form
    [GridColumn(Order = 1, Width = 80, Sortable = false)]
    [FormField(ReadOnly = true)]
    public int Id { get; set; }

    [GridColumn(Order = 2, Width = 200)]
    [FormField(Label = "Product Name", Type = FieldType.Text, Required = true, MaxLength = 100, Order = 1)]
    public string Name { get; set; } = string.Empty;

    [GridColumn(Order = 3, Width = 300)]
    [FormField(Label = "Description", Type = FieldType.TextArea, MaxLength = 500, Order = 2)]
    public string? Description { get; set; }

    [GridColumn(Order = 4, Width = 150, Format = "currency")]
    [FormField(Label = "Price", Type = FieldType.Number, Required = true, Order = 3)]
    public decimal Price { get; set; }

    // Dropdown with remote data — RelatedEntity points to the API endpoint
    [GridColumn(Order = 5, Width = 150)]
    [FormField(Label = "Category", Type = FieldType.Dropdown, Order = 4, RelatedEntity = "categories")]
    public int? CategoryId { get; set; }

    // Auto-detected: property ends with "Id" so MetadataGenerator infers the endpoint automatically
    [GridColumn(Order = 6, Width = 150)]
    [FormField(Label = "Supplier", Type = FieldType.Dropdown, Order = 5)]
    public int? SupplierId { get; set; }

    // Radio with static options
    [GridColumn(Order = 7, Width = 120)]
    [FormField(Label = "Status", Type = FieldType.Radio, Required = true, Order = 6,
        Options = new[] { "Active", "Inactive", "Discontinued" })]
    public string Status { get; set; } = "Active";

    // Checkbox
    [GridColumn(Order = 8, Width = 100)]
    [FormField(Label = "Featured", Type = FieldType.Checkbox, Order = 7)]
    public bool IsFeatured { get; set; }

    // Tag input — stored as comma-separated string on the backend
    [GridColumn(Order = 9, Width = 200)]
    [FormField(Label = "Tags", Type = FieldType.TagInput, Order = 8)]
    public string? Tags { get; set; }

    // Date picker
    [GridColumn(Order = 10, Width = 130)]
    [FormField(Label = "Expiry Date", Type = FieldType.DateTime, Order = 9)]
    public DateTime? ExpiryDate { get; set; }
}
```

### 2. Implement IUserTokenProvider

`UseAutoUI` registers a `POST /api/account/login` endpoint that issues JWT tokens. You control the authentication logic by implementing `IUserTokenProvider`. The interface has a single async method — validate credentials, build the `UserDTO`, and return it. Return `null` to reject the login.

```csharp
using Chd.AutoUI.Extensions;
using Chd.Security.DTOs;
using Chd.Security.Models;

public class AppUserTokenProvider : IUserTokenProvider
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _hasher;

    public AppUserTokenProvider(AppDbContext db, IPasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<UserDTO?> GetUserTokenInfoAsync(UserModel model)
    {
        var user = await _db.Users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.UserName == model.UserName);

        if (user == null || !_hasher.Verify(model.Password, user.PasswordHash))
            return null;

        return new UserDTO
        {
            UserName = user.UserName,
            Roles = user.Roles.Select(r => r.Name).ToList(),
            ExpirationSecond = 3600
        };
    }
}
```

#### ASP.NET Core Integration (Recommended)

One call registers the provider, JWT, metadata, and login:

```csharp
using Chd.AutoUI.Extensions;
using Chd.Pos.Core.DTOs;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();

var app = builder.UseAutoUI<AppUserTokenProvider>(typeof(ProductDto).Assembly);

app.MapControllers();
app.Run();
```

The API now exposes:
- `GET /api/metadata` - Returns all entities with `[AutoCRUD]` attribute
- `GET /api/metadata/{entityName}` - Returns metadata for specific entity (e.g., `/api/metadata/ProductDto`)

---

MetadataGenerator.GenerateMetadata and MetadataGenerator.ScanAssemblyForEntities are internal. The metadata is available through the endpoints above.

| Property | Type | Description |
|---|---|---|
| `UserName` | string | Becomes the JWT subject (`sub` claim) |
| `Roles` | `List<string>` | Each role maps to a role claim in the token |
| `ExpirationSecond` | int? | Token lifetime in seconds (default: 3600). The value is rounded up to whole minutes, so 90 gives a token that lives 120 seconds. |

Because the provider is resolved from DI, you can inject DbContext, password hashers, external identity services, or anything else through the constructor.

---

## Permission Management

Permissions are defined on your data model instead of being scattered across controllers and React components.

### Defining Permissions in C#

Put the permission attributes on the DTO class. Each attribute lists the roles allowed to perform that action.

```csharp
[AutoCRUD(Title = "Products", Route = "/products")]
[CreatePermission("Admin", "Manager")]   // who can create
[UpdatePermission("Admin", "Editor")]    // who can edit
[DeletePermission("Admin")]              // who can delete
// an empty read list = everyone can read (open)
public class ProductDto { ... }
```

Roles are strings — they match the role claims in your JWT. The `IUserTokenProvider` you implement sets those roles when issuing a token.

### What the Metadata Looks Like

When the frontend calls `GET /api/metadata/ProductDto`, the permissions are part of the response:

```json
{
  "entityName": "ProductDto",
  "title": "Products",
  "permissions": {
    "create": ["Admin", "Manager"],
    "read": [],
    "update": ["Admin", "Editor"],
    "delete": ["Admin"]
  },
  "properties": [...]
}
```

An empty `read` array means no restrictions — everyone can see the list.

### Consuming Permissions in React

The `qp-auto-ui-react` components read the `permissions` field from the metadata and compare it against the current user's roles (fetched from `GET /api/me`). The Create button is hidden if the user lacks the create role. The Edit and Delete buttons follow the same logic.

```tsx
// The DynamicGrid component does this internally:
const can = (action: 'create' | 'update' | 'delete') => {
  const allowed = metadata.permissions?.[action] ?? [];
  if (allowed.length === 0) return true;             // no restriction
  return currentUser?.roles?.some(r => allowed.includes(r)) ?? false;
};

// Create button only renders if can('create') is true
// Edit/Delete only render if can('update') / can('delete') is true
```

No extra configuration needed in React — the permission flow is automatic once the attributes are on the DTO.

---

## Exposed Endpoints

These are registered automatically when you call `UseAutoUI`:

| Method | Path | Auth required | Description |
|---|---|---|---|
| `GET` | `/api/metadata` | No | All `[AutoCRUD]` entity metadata in the assembly |
| `GET` | `/api/metadata/{entityName}` | No | Metadata for a single entity by class name |
| `GET` | `/api/me` | Yes (JWT) | Current user — `{ id, name, roles }` |
| `POST` | `/api/account/login` | No | Issues a JWT token via `IUserTokenProvider` |

Login request:

```bash
POST /api/account/login
Content-Type: application/json

{ "UserName": "admin", "Password": "your-password" }
```

Response:

```json
{ "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..." }
```

---

## Attribute Reference

### AutoCRUD

Applied to a class. Marks the DTO for inclusion in the metadata scan and defines entity-level UI settings.

```csharp
[AutoCRUD(
    Title = "Products",
    Icon = "shopping-bag",
    Route = "/products",
    Description = "Manage your product catalog"
)]
public class ProductDto { }
```

| Property | Type | Description |
|---|---|---|
| `Title` | string | Display name shown in headers and navigation |
| `Icon` | string | Icon identifier — emoji or a CSS class name (depends on your icon library) |
| `Route` | string | Frontend route path, e.g. `/products` |
| `Description` | string | Short description displayed below the title |

---

### GridColumn

Applied to a property. Controls whether and how the field appears in a data table.

```csharp
[GridColumn(
    Order = 3,
    Width = 150,
    Sortable = true,
    Filterable = true,
    Format = "currency",
    Hidden = false
)]
public decimal Price { get; set; }
```

| Property | Type | Default | Description |
|---|---|---|---|
| `Order` | int | 0 | Column position left to right |
| `Width` | int | 150 | Column width in pixels |
| `Sortable` | bool | true | Allows column sorting |
| `Filterable` | bool | true | Allows column filtering |
| `Format` | string | null | `"currency"`, `"date"`, `"percent"`, `"number"` |
| `Hidden` | bool | false | Hides the column from the grid but still includes it in metadata |

---

### FormField

Applied to a property. Controls whether and how the field appears in create/edit forms.

```csharp
[FormField(
    Label = "Product Name",
    Type = FieldType.Text,
    Required = true,
    MaxLength = 100,
    Placeholder = "Enter product name",
    Order = 1,
    ReadOnly = false
)]
public string Name { get; set; } = string.Empty;
```

| Property | Type | Default | Description |
|---|---|---|---|
| `Label` | string | property name | Field label text |
| `Type` | FieldType | Text | Input type (see field types below) |
| `Required` | bool | false | Marks the field as required |
| `MaxLength` | int | 0 | Maximum allowed characters |
| `Placeholder` | string | null | Placeholder text |
| `Order` | int | 0 | Field position in the form |
| `ReadOnly` | bool | false | Renders the field as non-editable |
| `ValidationPattern` | string | null | Regex pattern for client-side validation |
| `RelatedEntity` | string | null | For Dropdown/MultiSelect — API endpoint to load options from |
| `DisplayProperty` | string | `"Name"` | Property name to show as option label |
| `ValueProperty` | string | `"Id"` | Property name to use as option value |
| `Options` | string[] | null | For Radio/Select — static list of options |
| `Accept` | string | null | For File — accepted MIME types, e.g. `"image/*"` |
| `Multiple` | bool | false | For File — allow multiple file selection |
| `AutocompleteEndpoint` | string | null | For Autocomplete — search endpoint URL |
| `AutocompleteMinChars` | int | 2 | For Autocomplete — minimum chars before search triggers |
| `TreeEntity` | string | null | For TreeSelect — endpoint returning hierarchical data |
| `AllowCustomTags` | bool | false | For TagInput — allow user-defined tags not in suggestions |
| `TagSuggestions` | string[] | null | For TagInput — preset tag suggestions |
| `ColorFormat` | string | `"hex"` | For ColorPicker — `"hex"` or `"rgb"` |
| `ImageMaxWidth` | int | null | For ImagePreview — max width in pixels |
| `ImageMaxHeight` | int | null | For ImagePreview — max height in pixels |
| `IsRange` | bool | false | For DateRangePicker — enables two-date selection |
| `EditorConfig` | string | null | For RichTextEditor — configuration passed to the editor |

---

### Field Types

| Type | Description | Key Options |
|---|---|---|
| `Text` | Single-line text | `MaxLength`, `Placeholder`, `ValidationPattern` |
| `Number` | Numeric input | — |
| `Email` | Email address | `ValidationPattern` |
| `TextArea` | Multi-line text | `MaxLength`, `Placeholder` |
| `DateTime` | Date and time picker | — |
| `Checkbox` | Boolean toggle | — |
| `Radio` | Radio button group | `Options` (required) |
| `Dropdown` | Single-select dropdown | `RelatedEntity` or `Options`, `DisplayProperty`, `ValueProperty` |
| `MultiSelect` | Multi-select with chips | `RelatedEntity`, `DisplayProperty`, `ValueProperty` |
| `File` | File upload | `Accept`, `Multiple` |
| `TagInput` | Freeform tag entry | `AllowCustomTags`, `TagSuggestions` |
| `Autocomplete` | Search-as-you-type | `AutocompleteEndpoint`, `AutocompleteMinChars` |
| `RichTextEditor` | WYSIWYG HTML editor | `EditorConfig` |
| `ImagePreview` | Image upload + preview | `Accept`, `ImageMaxWidth`, `ImageMaxHeight` |
| `TreeSelect` | Hierarchical select | `TreeEntity` |
| `ColorPicker` | Color selector | `ColorFormat` |
| `DateRangePicker` | Two-date range | `IsRange = true` |
| `Stepper` | Multi-step form grouping | — |

---

### Permission Attributes

Applied to a class. The metadata generator reads these and includes them in the `permissions` object of the JSON output.

```csharp
[CreatePermission("Admin", "Manager")]
[UpdatePermission("Admin", "Editor")]
[DeletePermission("Admin")]
public class ProductDto { }
```

If neither custom permission attributes nor `[Authorize]` are present on the class, all actions are permitted by default.

---

## JSON Metadata Format

This is the response for the ProductDto in the quick start, shortened to three properties. The API writes camelCase names and includes properties whose value is null, 0 or false. The property type is the TypeScript type: number, boolean, date for DateTime and DateOnly, otherwise string. The form type is the FieldType name in lowercase. Static Options are returned as label/value pairs.

```json
{
  "entityName": "ProductDto",
  "title": "Products",
  "icon": "shopping-bag",
  "route": "/products",
  "description": "Manage your product catalog",
  "properties": [
    {
      "name": "Id",
      "type": "number",
      "grid": { "order": 1, "width": 80, "sortable": false, "filterable": true, "format": null, "hidden": false },
      "form": { "label": "Id", "type": "text", "required": false, "maxLength": 0, "readOnly": true, "order": 0 }
    },
    {
      "name": "Name",
      "type": "string",
      "grid": { "order": 2, "width": 200, "sortable": true, "filterable": true, "format": null, "hidden": false },
      "form": { "label": "Product Name", "type": "text", "required": true, "maxLength": 100, "order": 1 }
    },
    {
      "name": "SupplierId",
      "type": "number",
      "grid": { "order": 5, "width": 150, "sortable": true, "filterable": true, "format": null, "hidden": false },
      "form": { "label": "Supplier", "type": "dropdown", "relatedEntity": "suppliers", "displayProperty": "Name", "valueProperty": "Id", "order": 4 }
    }
  ],
  "permissions": {
    "create": ["Admin", "Manager"],
    "read": [],
    "update": ["Admin", "Editor"],
    "delete": ["Admin"]
  }
}
```

---

## Advanced Usage

### Assembly Scanning

GET /api/metadata returns the metadata of every class in the assembly that has [AutoCRUD]. The scan that builds this list writes "Scanned Types:" and the name of every type in the assembly to the console.

### Auto-Detection of Foreign Keys

If a form field is a `Dropdown` or `MultiSelect` and the property name ends with `Id`, the library infers the related endpoint automatically:

```csharp
// No RelatedEntity needed — "SupplierId" → MetadataGenerator sets relatedEntity to "suppliers"
[FormField(Label = "Supplier", Type = FieldType.Dropdown, Order = 5)]
public int? SupplierId { get; set; }
```

You can still set `RelatedEntity` explicitly if your endpoint name does not follow the convention.

### Obsolete Overload

The old `UseAutoUI(assembly, Func<UserModel, UserDTO>)` overload still works but is marked `[Obsolete]`. Migrate to `UseAutoUI<TProvider>(assembly)` when you get the chance — it integrates properly with DI and supports async validation.

```csharp
// Old (still works, but obsolete)
var app = builder.UseAutoUI(assembly, UserRepository.GetUserTokenInfo);

// New (recommended)
var app = builder.UseAutoUI<UserRepository>(typeof(ProductDto).Assembly);
```

---

## Roadmap

- [x] React integration (`qp-auto-ui-react`)
- [x] Role-based permission attributes
- [x] Built-in JWT authentication endpoint
- [x] Auto-detection of foreign key dropdown relationships
- [ ] Vue.js support
- [ ] Angular support
- [ ] Blazor support
- [ ] Improved localization and multi-language labels
- [ ] Advanced grid features (grouping, virtual scroll, export)

---

## 🔗 Related Projects

| Project | Description |
|---|---|
| [Chd.AutoUI.EF](https://www.nuget.org/packages/Chd.AutoUI.EF) | Generic repository pattern built on EF Core, works with this package |
| [qp-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react) | React components that consume the metadata and render dynamic forms and grids |
| [AutoUI Demo](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/AutoUI/Chd.Pos.Api) | Full POS demo showing the library in a complete application |
| [All Demo Projects](https://github.com/mehmet-yoldas/Chd.Tutorials) | All CHD tutorials, benchmarks and test projects |

---

## 📄 License

MIT

