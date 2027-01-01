# Chd.Migrations Reference

Detailed reference for [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations/).

## Contents

- [🧐 About](#-about)
- [Features](#features)
- [🚀 Quick Start](#-quick-start)
- [How Migrations Are Applied](#how-migrations-are-applied)
- [Database Integration (DI)](#database-integration-di)
- [Configuration](#configuration)
- [Writing Migrations](#writing-migrations)
- [Comprehensive Fluent Migration Reference](#comprehensive-fluent-migration-reference)
- [Advanced Usage & Best Practices](#advanced-usage--best-practices)
- [Production Tips & Troubleshooting](#production-tips--troubleshooting)
- [❓ FAQ](#-faq)
- [Feature Comparison](#feature-comparison)
- [Tutorials & Tests](#tutorials--tests)
- [✍️ Authors](#-authors)
- [Acknowledgements](#acknowledgements)

---


## 🧐 About

**Chd.Migrations** is an attribute-based, fluent database migration library for .NET, built on FluentMigrator.  
Manage schema and data versioning for PostgreSQL, Oracle, MsSQL, and SQLite using clean C# and a proven migration approach.  
Schema and data changes are written as C# migration classes instead of SQL scripts or CLI steps.

---

## Features

- Attribute-based versioned migrations: `[Migration(version, author)]`
- Fluent API for schema and data operations: Create, Alter, Drop, Insert, Update, Delete, Index, Constraints, Execute SQL, and more.
- Auto-discovers all migration classes in your project (no manual registration)
- **Runs all pending migrations automatically at app startup, in a background thread for speed and safety**
- Tracks migration history using a dedicated `VersionInfo` table
- Supports both **startup** and **on-demand** migration triggers
- Thread-safe, standardized and production tested
- Targets .NET 10 (`net10.0`)

---

## 🚀 Quick Start

1. **Install:**  
   ```bash
   dotnet add package Chd.Migrations --version 10.1.0
   ```

2. **Configure your connection strings:**
   ```json
   "ConnectionStrings": {
     "PostgreSQLTest": "Host=localhost;Port=5432;Database=my_db;User ID=postgres;Password=xxx;",
     "OracleTest":"Data Source=...;User Id=...;Password=...;",
     "MsSQLTest": "Server=...;Database=...;User Id=...;Password=...;",
     "SQLiteTest": "Data Source=mydb.db;"
   }
   ```

3. **Register your migration(s) in DI** (choose the database you use):
   ```csharp
   // In Program.cs
   builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "PostgreSQLTest");
   ```

---

## How Migrations Are Applied

- **Automatic & Threaded:**  
  `AddMigration<T>` starts the pending migrations on a background thread, so application startup is not blocked. Migration errors on this thread are logged, not thrown to the caller. Use `MigrateAsync<T>` when startup should wait for migrations and see failures.
- **On-demand, anywhere:**  
  Trigger migrations anytime with `DatabaseMigration.RunMigration<T>(...)` (CLI tools, admin panels, deployment hooks, etc.).
- **Version tracking:**  
  The `VersionInfo` table records which migrations have been applied, so a migration is not run twice.
- **Production use:**  
  Used in enterprise, microservice and other production deployments.

---

## Database Integration (DI)

### PostgreSQL

Register PostgreSQL migrations with the name of the connection string.

```csharp
builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "PostgreSQLTest");
```
### Oracle

Register Oracle migrations the same way.

```csharp
builder.Services.AddMigration<Program>(DatabaseType.Oracle, "OracleTest");
```
### MsSQL

Register SQL Server migrations the same way.

```csharp
builder.Services.AddMigration<Program>(DatabaseType.MsSQL, "MsSQLTest");
```
### SQLite

Register SQLite migrations the same way.

```csharp
builder.Services.AddMigration<Program>(DatabaseType.SQLite, "SQLiteTest");
```
### On-demand Migration

`RunMigration` takes the full connection string instead of its name.

```csharp
DatabaseMigration.RunMigration<Program>(DatabaseType.PostgreSQL, "YourFullConnectionStringHere");
```
*(Runs migrations on demand, in a background thread.)*

---

## Configuration

Set your databases in `appsettings.json` (or any .NET config provider):

```json
"ConnectionStrings": {
  "PostgreSQLTest": "Host=localhost;Port=5432;Database=my_db;User ID=postgres;Password=xxx;",
  "OracleTest": "Data Source=...;User Id=...;Password=...;",
  "MsSQLTest": "Server=...;Database=...;User Id=...;Password=...;",
  "SQLiteTest": "Data Source=mydb.db;"
}
```

---

## Writing Migrations

### Schema Migration Example

A schema migration creates a table in `Up` and drops it in `Down`.

```csharp
[Migration(1, "Mehmet Yoldaş")]
public class StudentTableMigration : Migration
{
    public override void Up()
    {
        Create.Table("student")
            .WithIdColumn()
            .WithColumn("first_name").AsString().NotNullable()
            .WithColumn("last_name").AsString(255)
            .WithColumn("user_name").AsString()
            .WithColumn("birth_date").AsDate().Nullable();
    }
    public override void Down()
    {
        Delete.Table("student");
    }
}
```
*Creates a table with primary key and string/date columns. Down() removes it.*

---

### Data Migration Example

A data migration inserts rows.

```csharp
[Migration(1000001, "Mehmet Yoldaş")]
public class SeedStudents : Migration
{
    public override void Up()
    {
        Insert.IntoTable("student").Row(new { first_name = "Mehmet", last_name = "Yoldaş", user_name = "mehmetyoldas", birth_date = DateTime.Now });
        Insert.IntoTable("student").Row(new { first_name = "Ali", last_name = "Yılmaz", user_name = "aliyilmaz", birth_date = DateTime.Now });
    }
    public override void Down()
    {
        // Remove seeded data if possible
    }
}
```
*Inserts several rows; Down() can delete or ignore as needed.*

---

## Comprehensive Fluent Migration Reference

Below is a reference of the most common migration operations—with short explanations.

### CREATE TABLE

Create a table with an identity key, a unique column and typed columns.

```csharp
Create.Table("users")
    .WithIdColumn()
    .WithColumn("name").AsString().NotNullable()
    .WithColumn("email").AsString(255).Unique()
    .WithColumn("created_at").AsDateTime().WithDefaultValue(DateTime.UtcNow);
```
*Create a table, use different column types, unique constraint, and default value.*

---

### ALTER TABLE (ADD COLUMN)

Add a column to an existing table.

```csharp
Alter.Table("users").AddColumn("is_active").AsBoolean().WithDefaultValue(true);
```
*Add a boolean column with default.*

---

### INSERT DATA

Insert a row from an anonymous object.

```csharp
Insert.IntoTable("users").Row(new { name = "Jane", email = "jane@site.com", created_at = DateTime.UtcNow });
```
*Insert a row into a table.*

---

### UPDATE DATA

Update the rows that match the `Where` object.

```csharp
Update.Table("users").Set(new { email = "jane@newmail.com" }).Where(new { name = "Jane" });
```
*Update matching rows using an anonymous object as WHERE filter.*

---

### DELETE DATA

Delete the rows that match the given values.

```csharp
Delete.FromTable("users").Row(new { name = "Jane" });
```
*Delete a row with matching field(s).*

---

### DROP COLUMN

Remove a column from a table.

```csharp
Delete.Column("is_active").FromTable("users");
```
*Remove a column.*

---

### CREATE INDEX

Create an index on one or more columns.

```csharp
Create.Index("ix_users_email")
    .OnTable("users")
    .OnColumn("email")
    .Ascending()
    .Unique();
```
*Index definition—ascending, unique.*

---

### ADD FOREIGN KEY

Create a foreign key between two tables.

```csharp
Create.ForeignKey("fk_orders_user")
    .FromTable("orders").ForeignColumn("user_id")
    .ToTable("users").PrimaryColumn("id")
    .OnDelete(System.Data.Rule.Cascade);
```
*Create a foreign key with cascade.*

---

### EXECUTE RAW SQL

Run SQL directly when the fluent API is not enough.

```csharp
Execute.Sql("UPDATE users SET is_active = 1 WHERE is_active IS NULL");
```
*Direct SQL execution for advanced or data-fix scenarios.*

---

### RENAME TABLE / COLUMN

Rename a table or a column.

```csharp
Rename.Table("old_users").To("users");
Rename.Column("surname").OnTable("users").To("last_name");
```
*Rename any table or column.*

---

## Advanced Usage & Best Practices

- **Don’t forget Down() methods:** Guarantee safe rollbacks in migrations, especially for destructive ops.
- **Versioning Strategy:** Use ascending integer versions; recommend < 1,000,000 for schema, ≥ 1,000,000 for data.
- **Chained/Multi-table migrations:** A migration can change several tables in its `Up()` and `Down()` methods.
- **CI/CD:** Migrations run at application startup or on demand, so they fit automated deployments.

---

## Production Tips & Troubleshooting

- **Migration not running?**  
  - Confirm [Migration] attribute & base class; check namespace is discoverable.
  - Ensure you call the correct `AddMigration<T>` root class in DI.
- **Migration errors:**  
  - Fix the migration, re-deploy—system will retry safely. Check the `VersionInfo` table for current state.
- **Order and atomicity:**  
  - Always version and order migrations strictly! Never modify applied migrations—append new ones only for any fix.
- **Failure Recovery:**  
  - Well-written Down() enables you to revert migrations if you ever need emergency rollback.

---

## ❓ FAQ

**Q: Can I use the same library for multiple databases?**  
Yes, register each DB via AddMigration<T>(DatabaseType, ConnectionStringKey) in DI. Each keeps its own migration chain.

**Q: I want to trigger migrations from an admin panel or after deployment.**  
Just use the On-Demand API:  
```csharp
DatabaseMigration.RunMigration<Program>(DatabaseType.MsSQL, "connectionstring");
```

**Q: Is it safe for production, CI/CD, and cloud?**  
Yes. Applied migrations are recorded in the `VersionInfo` table and are not run again. For production startup, prefer `MigrateAsync<T>` so a failed migration is reported to the caller.

**Q: Can I write fully custom SQL if needed?**  
Yes—use the Execute.Sql(...) method for any edge-case, batch, or one-off data fix.

---

## Feature Comparison

| Feature            | Chd.Migrations | FluentMigrator | EF Core Migrations | Flyway (Java) |
|--------------------|:--------------------:|:--------------:|:------------------:|:-------------:|
| Attribute Versioning| ✅                  | ✅             | ❌                 | ❌            |
| Fluent C# DSL      | ✅                   | ✅             | Limited            | ❌            |
| Multi-Database     | ✅                   | ✅             | Partial            | ✅            |
| On-Demand Trigger  | ✅                   | ✅             | Partial            | ✅            |
| DI Integration     | ✅                   | Partial        | ✅                 | ❌            |
| Version Tracking   | ✅                   | ✅             | ✅                 | ✅            |

---

## Tutorials & Tests

Working samples, unit tests, load tests and benchmarks for CHD packages are available in the public [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials) repository.

---

## ✍️ Authors

- Mehmet Yoldaş ([mehmet-yoldas](https://www.linkedin.com/in/mehmet-yoldas/))

See also [contributors on NuGet](https://www.nuget.org/profiles/mehmetyoldas)

---

## Acknowledgements

- Inspired by FluentMigrator, EF, and Flyway
- Special thanks to organizations and engineers who have tested and improved this library in critical production environments

---
