# Chd Identity Server

This screen edits the rows in `service_authorization_db`. The schema and the seed rows are the migrations from `Library.Security.IdentityServer`. `AddMigration` applies them on the tutorial PostgreSQL server (port 3333).

`EntityGenerator.bat` scaffolds `ServiceAuthorizationDBContext` into `Entities`. The API reads and edits those entities.

[Türkçe](README.tr.md)

## Open it

Run `Chd.Tutorials.Launcher` and choose **10**. Docker Desktop must be running. The launcher starts PostgreSQL.

| What | Address |
|---|---|
| Chd Identity Server | http://localhost:3365 |
| Identity API | http://localhost:3364 |
| Office doors | http://localhost:3363 |

The password is the same as the name. Application `Office`. `admin` opens every page. `selman` opens Orders, `selim` Payroll, and `taha` Supplies. `munibe` can see Notices and cannot add or edit a row. Office doors asks `POST /TokenBuilder/login` for the token. Add a user or change a role here, then sign in on the office screen again.

## Libraries used in this demo

The API project references [Chd.Security](https://www.nuget.org/packages/Chd.Security) and [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations). It also lists the `Chd.Common` package; no `Chd.Common` type is used in this project's code.

### Chd.Security in this demo

**Where it is wired.** `Program.cs` registers JWT handling in one call and then turns the middleware on:

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
// ...
app.UseAuthentication();
app.UseAuthorization();
```

The call reads the `Jwt` section of `appsettings.json`. Here it is in symmetric mode, so the same shared secret signs and validates tokens:

```json
"Jwt": {
  "Key": "<shared secret>",
  "Issuer": "http://localhost:3364/TokenBuilder/login",
  "Audience": "http://localhost:3364/TokenBuilder/login",
  "Mode": "Symmetric"
}
```

**What it does here.** `TokenBuilderController` is the sign-in endpoint, `POST /TokenBuilder/login`. It finds the user and the application in the database, then asks the library's `ITokenService` to build the token with the user's roles and the application's ticket lifetime:

```csharp
public TokenBuilderController(ServiceAuthorizationDBContext db, ITokenService tokens) { ... }

[AllowAnonymous]
[HttpPost("login")]
public string Login(UserModel userModel)
{
    // ... look up the user, the application and the roles in the database ...
    return _tokens.BuildToken(new UserDTO
    {
        Id = match.Id,
        UserName = match.Name,
        Actor = match.Actor,
        Roles = match.Roles,
        AuthenticationType = (global::AuthenticationType)(match.AuthenticationTypeId ?? 0),
    }, minutes) ?? "Error";
}
```

`UserModel`, `UserDTO` and `ITokenService` come from `Chd.Security`. The office API validates the returned token, see [Chd.Office.Api](../Chd.Office.Api/README.md#what-the-api-runs).

**See it working.** Run menu **10** and sign in on the office screen (http://localhost:3363) as `admin` with the password `admin`. The screen gets its token from this endpoint, and the doors that open follow the roles stored here.

### Chd.Migrations in this demo

**Where it is wired.** `Program.cs` applies the migrations in this assembly to the PostgreSQL connection named `MigratedConnection`:

```csharp
builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "MigratedConnection");
```

**What it does here.** The migrations are FluentMigrator classes in the `Migrations` folder. `ShemaChanges_V1.cs` creates the tables (versions 1, 2 and 4 to 8) and `DataChanges_V1.cs` inserts the starting rows (versions 1000000 to 1000004: authentication types, the users, roles, the application and their links):

```csharp
[Migration(1, "Mehmet Yoldaş")]
public class ShemaChanges_V1 : Migration
{
    public override void Up()
    {
        Create.Table("user").WithIdColumn().
        WithColumn("name").AsString().
        WithColumn("email").AsString().
        WithColumn("password").AsString().
        WithColumn("description").AsString();
    }
}
```

Two small helpers in `IdentityDatabase.cs` surround it. `EnsureAsync` creates the `service_authorization_db` database if it is missing, because the migrations need an existing database. `WaitForUserTable` waits up to 30 seconds for the `user` table and throws `Chd.Migrations did not create the user table.` if it never appears.

**See it working.** Run menu **10**. The first start creates the database and applies the migrations. The Chd Identity Server screen (http://localhost:3365) then lists the users and roles that the seed migration inserted.
