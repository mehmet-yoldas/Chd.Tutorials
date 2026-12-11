# Office doors

This screen asks the identity API for a token, then opens Orders, Payroll, Supplies, and Notices from the roles on that token. Each page is a list you can add to, edit, and delete. Users and roles are edited on [Chd Identity Server](../Chd.Identity.Api/README.md).

[Türkçe](README.tr.md)

## Open it

Run `Chd.Tutorials.Launcher` and choose **10**. The launcher opens the tables. This screen is the link on that page.

| What | Address |
|---|---|
| Office doors | http://localhost:3363 |
| Office API | http://localhost:3366 |

The password is the same as the name. Application `Office`.

| Name | What opens |
|---|---|
| admin | Every page |
| clerk | Orders |
| accountant | Payroll |
| keeper | Supplies |
| desk | Notices |
| lead | Orders and Payroll |
| reader | Notices, view only |

## What the API runs

`UseJwtTokenAuthorization` reads the same `Jwt` section the identity API signs with.

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
```

Sign-in posts the name, the password, and the application to the identity API.

```csharp
using var response = await client.PostAsJsonAsync("http://localhost:3364/TokenBuilder/login", new
{
    userName = request.UserName,
    password = request.Password,
    applicationName = application,
});
```

Each door reads the role on the token.

```csharp
[Authorize(Roles = "Orders")]
[HttpPost("orders")]
```
