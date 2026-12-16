# Office API (Asymmetric / RSA)

Same API as [Chd.Office.Api](../Chd.Office.Api/README.md). Only the `Jwt` section changes: it validates tokens with the RSA **public** key and has no private key. Port **3368**.

```json
"Jwt": {
  "Mode": "Asymmetric",
  "Issuer": "http://localhost:3367/TokenBuilder/login",
  "Audience": "http://localhost:3367/TokenBuilder/login",
  "PublicKeyPath": "../keys/public.xml"
}
```

`Program.cs` is the same single line as the symmetric one:

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
```

Start [Chd.Identity.Asymmetric.Api](../Chd.Identity.Asymmetric.Api/README.md) first: it creates `Security/keys/public.xml`. Start this API from its own folder because the key path is relative.

[Türkçe](README.tr.md)

## Libraries used in this demo

The API project references one Chd package, [Chd.Security](https://www.nuget.org/packages/Chd.Security).

### Chd.Security in this demo

**Where it is wired.** `Program.cs` registers JWT validation with one call and turns the middleware on:

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
// ...
app.UseAuthentication();
app.UseAuthorization();
```

The call reads the `Jwt` section of `appsettings.json`. In asymmetric mode this API only needs the public key, so there is no `PrivateKeyPath`:

```json
"Jwt": {
  "Mode": "Asymmetric",
  "Issuer": "http://localhost:3367/TokenBuilder/login",
  "Audience": "http://localhost:3367/TokenBuilder/login",
  "PublicKeyPath": "../keys/public.xml"
}
```

**What it does here.** Incoming bearer tokens are validated against `public.xml`, and the roles in the token drive the doors. `WorkController` has the same `[Authorize(Roles = "...")]` attributes as [Chd.Office.Api](../Chd.Office.Api/README.md#what-the-api-runs):

```csharp
[Authorize(Roles = "Orders")]
[HttpGet("orders")]
public IActionResult Orders() => Ok(OfficeWork.List("orders"));
```

Sign-in is forwarded to the asymmetric identity API on port 3367 (`http://localhost:3367/TokenBuilder/login`), see [Chd.Identity.Asymmetric.Api](../Chd.Identity.Asymmetric.Api/README.md#chdsecurity-in-this-demo).

**See it working.** Run menu **11** and sign in as `selman` (password `selman`): only Orders opens. Signing in as `admin` opens every page.
