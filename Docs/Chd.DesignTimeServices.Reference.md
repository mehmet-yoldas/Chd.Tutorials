# Chd.DesignTimeServices Reference

Detailed reference for [Chd.DesignTimeServices](https://www.nuget.org/packages/Chd.DesignTimeServices/). The package README covers installation and the main usage.

[![NuGet](https://img.shields.io/nuget/v/Chd.DesignTimeServices.svg)](https://www.nuget.org/packages/Chd.DesignTimeServices/)
[![Downloads](https://img.shields.io/nuget/dt/Chd.DesignTimeServices.svg)](https://www.nuget.org/packages/Chd.DesignTimeServices/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

**Chd.DesignTimeServices** adds Turkish-aware pluralization to EF Core on .NET 10:

- **Scaffold (DB-first):** singularize / pluralize + case-preserving naming for `dotnet ef dbcontext scaffold`
- **Code First:** only **pluralize** — map entity class names to Turkish plural table names via `UseChdTurkishTableNames()`

### What Does It Do?

- **Turkish Pluralizer (scaffold):** Singularizes `-lar / -ler / -lari / -leri` table names into entity names and pluralizes them back for `DbSet` names, with vowel harmony and possessive (iyelik) suffix handling.
- **Turkish table names (Code First):** `Siparis` → table `Siparisler` using the same pluralize rules (no singularize).
- **Uses Your Existing Entities (scaffold):** Reads the file names in your `Entities` folder and prefers those names when it singularizes, so re-scaffolding keeps the class names you already have.
- **Case-Preserving Naming (scaffold):** Keeps uppercase letters from table and column names such as abbreviations (`SMS`, `TC`).
- **Zero Code (scaffold):** The package registers itself on install. No `IDesignTimeServices` class to write in your project.
- **Configurable:** Entity folders, file pattern and every feature can be set with a JSON file or environment variables.

### Who Is It For?

- **Database-first teams** with Turkish table and column names
- **Code First teams** that want Turkish plural table names without `[Table]` on every entity
- **Projects that re-scaffold often** and want stable entity names between runs
- **Anyone** tired of renaming `Siparisler` / `Siparisler1` style classes after every scaffold

---

## Table of Contents

- [Installation](#-installation)
- [Quick Start Guide](#-quick-start-guide)
- [Code First (table pluralize only)](#code-first-table-pluralize-only)
- [Advanced Configuration (Optional)](#advanced-configuration-optional)
- [How It Works](#how-it-works)
- [Tutorials](#tutorials)
- [Troubleshooting](#troubleshooting)
- [FAQ](#-faq)
- [Related CHD Packages](#-related-chd-packages)

---

## 📦 Installation

Install the package into the **startup project** you run `dotnet ef` against:

```bash
dotnet add package Chd.DesignTimeServices --version 10.0.7
```

**NuGet Package Manager:**
```powershell
Install-Package Chd.DesignTimeServices -Version 10.0.7
```

**Package Reference (.csproj):**
```xml
<PackageReference Include="Chd.DesignTimeServices" Version="10.0.7" />
```

The EF Core tools and design package are needed for scaffolding as usual:

```bash
dotnet tool install --global dotnet-ef
dotnet add package Microsoft.EntityFrameworkCore.Design
```

---

## 🚀 Quick Start Guide

### Step 1: Install the package

See [Installation](#-installation). On build, the package adds this attribute to your startup assembly so EF Core can find its design-time services:

```csharp
[assembly: DesignTimeServicesReference("Chd.DesignTimeServices.ScaffoldDesignTimeServices, Chd.DesignTimeServices")]
```

### Step 2: Scaffold

Run the usual scaffold command. The package is picked up automatically.

```bash
dotnet ef dbcontext scaffold "Server=.;Database=MyDb;Trusted_Connection=True;TrustServerCertificate=True" \
  Microsoft.EntityFrameworkCore.SqlServer \
  --output-dir Entities --context AppDbContext --force
```

No configuration or extra code is needed. Table names are singularized with Turkish rules and identifiers keep their uppercase letters.

---

## Code First (table pluralize only)

Scaffold needs both singularize and pluralize. Code First only needs **pluralize**: entity classes stay singular; table names become Turkish plurals.

In `OnModelCreating`, call this **after** your entity configuration:

```csharp
using Chd.DesignTimeServices;

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // ... entity configs, ToTable overrides, etc.

    modelBuilder.UseChdTurkishTableNames();
}
```

| Entity class | Table name |
|--------------|------------|
| `Siparis` | `Siparisler` |
| `Kitap` | `Kitaplar` |
| `UrunDetayi` | `UrunDetaylari` |

**Rules:**
- Explicit `ToTable(...)` or `[Table(...)]` is left unchanged.
- Owned types and derived TPH, TPT and TPC types are skipped.
- Names that already look plural (`...lar` / `...ler` / `...leri`) are skipped.

> Singularize and entity-folder scanning are **not** used for Code First.

Scaffold-only consumers can still keep the package out of publish output:

```xml
<PackageReference Include="Chd.DesignTimeServices" Version="10.0.7">
  <PrivateAssets>all</PrivateAssets>
  <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
</PackageReference>
```

---

## Advanced Configuration (Optional)

> These settings are optional. Use them if your entities are in an unusual folder or you want to turn a feature off.

Settings are resolved in this order: **environment variables**, then `chd.designtime.json`, then **defaults**. By default, existing entity names are read from a `*.Domain/Entities` or `Entities` folder, starting from the working directory (or the configuration file's folder, if one exists) and searching upwards.

### `chd.designtime.json`

The file is searched from the working directory upwards, so it can live in the project or the solution folder. Relative paths are resolved against the file's own folder.

```json
{
  // Folders that contain existing entity classes (file name = class name).
  // Empty: searches upwards for *.Domain/Entities, then Entities.
  "EntitiesPaths": [ "src/MyApp.Domain/Entities" ],

  // File pattern for entity files
  "EntityFilePattern": "*.cs",

  // Also scan subfolders of EntitiesPaths
  "IncludeSubdirectories": false,

  // Turkish pluralizer on/off
  "UseTurkishPluralizer": true,

  // Keep uppercase letters of table/column names on/off
  "PreserveUppercase": true
}
```

### Environment Variables

| Variable | Description | Example |
|----------|-------------|---------|
| `CHD_DESIGNTIME_ENTITIES_PATH` | Entity folders, separated by `;` on Windows and `:` on Linux/macOS. Relative to the working directory. | `src\MyApp.Domain\Entities` |
| `CHD_DESIGNTIME_ENTITY_FILE_PATTERN` | Entity file pattern | `*.cs` |
| `CHD_DESIGNTIME_INCLUDE_SUBDIRECTORIES` | Scan subfolders | `true` |
| `CHD_DESIGNTIME_TURKISH_PLURALIZER` | Turkish pluralizer on/off | `false` |
| `CHD_DESIGNTIME_PRESERVE_UPPERCASE` | Case-preserving naming on/off | `false` |

```powershell
$env:CHD_DESIGNTIME_ENTITIES_PATH = "..\MyApp.Domain\Entities"
dotnet ef dbcontext scaffold ...
```

### MSBuild Property

Turn off automatic registration, for example when you write your own `IDesignTimeServices`:

```xml
<PropertyGroup>
  <ChdDesignTimeServicesAutoRegister>false</ChdDesignTimeServicesAutoRegister>
</PropertyGroup>
```

---

## How It Works

1. On build, `build/Chd.DesignTimeServices.targets` adds a `DesignTimeServicesReference` attribute to your startup assembly.
2. `dotnet ef` reads that attribute and calls `Chd.DesignTimeServices.ScaffoldDesignTimeServices.ConfigureDesignTimeServices`.
3. Options are loaded and existing entity names are read from the entity folders.
4. EF's `IPluralizer` is replaced with `TurkishPluralizer`, and `ICandidateNamingService` with `PreserveUppercaseCandidateNamingService`.

---

## Tutorials

More tutorials and working samples are available in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

| Database name | Entity / property | DbSet |
|---------------|-------------------|-------|
| Table `Siparisler` | `Siparis` | `Siparisler` |
| Table `Kitaplar` | `Kitap` | `Kitaplar` |
| Table `UrunDetaylari` | `UrunDetayi` | `UrunDetaylari` |
| Table `SMSLoglar` | `SMSLog` | `SMSLoglar` |
| Column `TCKimlikNo` | `TCKimlikNo` | |

> Turkish morphology is not solved for every word. Rules and your existing entity names are used together, so keeping entity classes in `EntitiesPaths` gives the best results.

---

## Troubleshooting

### Issue: Scaffold output did not change

**Cause:** The attribute was not added, or the package is not in the startup project.

**Fix:**
1. Install the package into the project passed to `--startup-project` (or the current project).
2. Make sure `ChdDesignTimeServicesAutoRegister` is not `false` and `GenerateAssemblyInfo` is not disabled.
3. Rebuild, then scaffold again.

### Issue: Entity names are not taken from my existing classes

**Cause:** The entity folder was not found.

**Fix:** Set `EntitiesPaths` in `chd.designtime.json` or `CHD_DESIGNTIME_ENTITIES_PATH`, and check that file names match class names.

### Issue: Warning `EF1001`

The naming service uses an EF Core internal scaffolding API. The package is built against EF Core 10; use matching EF Core versions.

---

## ❓ FAQ

### **1. Does it ship with my application?**

If you use **Code First** (`UseChdTurkishTableNames`), yes — the package must be available when the model is built.  
If you use **scaffold only**, set `PrivateAssets="all"` on the package reference so it stays design-time.

### **2. Can I use only one of the scaffold features?**

Yes. Set `UseTurkishPluralizer` or `PreserveUppercase` to `false`.

### **3. Why is Code First only pluralize?**

Code First starts from singular CLR type names. Singularize and entity-folder matching exist for DB → C# scaffold, not for C# → DB.

### **4. I already have my own `IDesignTimeServices`.**

Set `ChdDesignTimeServicesAutoRegister` to `false` and call the package from your class:

```csharp
public class MyDesignTimeServices : IDesignTimeServices
{
    public void ConfigureDesignTimeServices(IServiceCollection services)
    {
        new Chd.DesignTimeServices.ScaffoldDesignTimeServices().ConfigureDesignTimeServices(services);
        // your registrations
    }
}
```


---

## 🔗 Related CHD Packages

| Package | Description | NuGet |
|---------|-------------|-------|
| **Chd.Common** | Infrastructure primitives (config, extensions, encryption) | [NuGet](https://www.nuget.org/packages/Chd.Common) |
| **Chd.AutoUI.EF** | Generic repository for EF Core | [NuGet](https://www.nuget.org/packages/Chd.AutoUI.EF) |

---

## Contributing

Found a bug? Have a feature request?

1. **Issues:** [GitHub Issues](https://github.com/mehmet-yoldas/Chd.Tutorials/issues)
2. **Pull Requests:** [GitHub PRs](https://github.com/mehmet-yoldas/Chd.Tutorials/pulls)

---

## 📄 License

This package is **free and open-source** under the MIT License.

---

**Made by the CHD Team**  

Issues and feedback are welcome in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

