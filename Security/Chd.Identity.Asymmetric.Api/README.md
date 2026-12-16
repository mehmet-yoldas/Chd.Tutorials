# Chd Identity API (Asymmetric / RSA)

Same API as [Chd.Identity.Api](../Chd.Identity.Api/README.md), but the token is signed with an RSA private key instead of a shared secret. Port **3367**.

`Security/keys/` contains a throwaway demo key pair (`private.xml` and `public.xml`) so F5 works out of the box; if the files are missing, the API creates them on the first start with `TokenService.GenerateRsaKeys`. In production you must generate fresh keys and never commit private keys. The private key stays here. Give only `public.xml` to the services that validate tokens, see [Chd.Office.Asymmetric.Api](../Chd.Office.Asymmetric.Api/README.md).

```json
"Jwt": {
  "Mode": "Asymmetric",
  "Issuer": "http://localhost:3367/TokenBuilder/login",
  "Audience": "http://localhost:3367/TokenBuilder/login",
  "PrivateKeyPath": "../keys/private.xml",
  "PublicKeyPath": "../keys/public.xml"
}
```

Key paths are relative to the project folder, so start it from this folder (`dotnet run` or Visual Studio). It uses the same PostgreSQL database as the symmetric API (port 3333, started by the launcher).

[Türkçe](README.tr.md)

## Libraries used in this demo

The API project references [Chd.Security](https://www.nuget.org/packages/Chd.Security) and [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations). It also lists the `Chd.Common` package; no `Chd.Common` type is used in this project's code.

### Chd.Security in this demo

**Where it is wired.** `Program.cs` resolves the two key paths from the `Jwt` section, creates the RSA key pair with the library if either file is missing, and registers JWT handling with the same call as the symmetric API:

```csharp
if (!File.Exists(privateKeyPath) || !File.Exists(publicKeyPath))
{
    TokenService.GenerateRsaKeys(privateKeyPath, publicKeyPath);
}
// ...
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
```

The `Jwt` section selects asymmetric mode. The paths are relative to the project folder:

```json
"Jwt": {
  "Mode": "Asymmetric",
  "Issuer": "http://localhost:3367/TokenBuilder/login",
  "Audience": "http://localhost:3367/TokenBuilder/login",
  "PrivateKeyPath": "../keys/private.xml",
  "PublicKeyPath": "../keys/public.xml"
}
```

**What it does here.** `TokenBuilderController` is identical to the one in [Chd.Identity.Api](../Chd.Identity.Api/README.md#chdsecurity-in-this-demo): `POST /TokenBuilder/login` finds the user and the roles and calls `ITokenService.BuildToken`. The only difference is the `Mode`: the token is now signed with the private key, and only this API holds it. [Chd.Office.Asymmetric.Api](../Chd.Office.Asymmetric.Api/README.md#chdsecurity-in-this-demo) validates it with `public.xml`.

**See it working.** Run menu **11** and sign in on the office screen. The office API on port 3368 accepts the token although it has no private key.

### Chd.Migrations in this demo

**Where it is wired.** The registration and the migration classes are the same as in the symmetric API, see [Chd.Migrations in Chd.Identity.Api](../Chd.Identity.Api/README.md#chdmigrations-in-this-demo):

```csharp
builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "MigratedConnection");
```

**What it does here.** It applies the same schema and seed migrations (`ShemaChanges_V1.cs`, `DataChanges_V1.cs`) to the same `service_authorization_db` database on port 3333. `IdentityDatabase.EnsureAsync` creates the database if it is missing, and `WaitForUserTable` waits until the migrations have created the `user` table.

**See it working.** Run menu **11**. The screen on http://localhost:3365 lists the same users and roles as in menu 10.
