# Ofis kapıları

Bu ekran token'ı kimlik API'sinden ister. Token üzerindeki role göre Orders, Payroll, Supplies ve Notices açılır. Her sayfa eklenebilir, değiştirilebilir ve silinebilir bir listedir. Kullanıcı ve roller [Chd Identity Server](../Chd.Identity.Api/README.tr.md) üzerinde düzenlenir.

[English](README.md)

## Açmak

`Chd.Tutorials.Launcher` ile **10**'u seçin. Launcher tabloları açar. Bu ekran o sayfadaki bağlantıdır.

| Ne | Adres |
|---|---|
| Ofis kapıları | http://localhost:3363 |
| Ofis API'si | http://localhost:3366 |

Parola adın aynısıdır. Uygulama `Office`.

| Ad | Ne açılır |
|---|---|
| admin | Her sayfa |
| clerk | Orders |
| accountant | Payroll |
| keeper | Supplies |
| desk | Notices |
| lead | Orders ve Payroll |
| reader | Notices, yalnız görüntüleme |

## API ne çağırır

`UseJwtTokenAuthorization`, kimlik API'sinin imzaladığı `Jwt` bölümünün aynısını okur.

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
```

Giriş, adı, parolayı ve uygulamayı kimlik API'sine gönderir.

```csharp
using var response = await client.PostAsJsonAsync("http://localhost:3364/TokenBuilder/login", new
{
    userName = request.UserName,
    password = request.Password,
    applicationName = application,
});
```

Her kapı, token üzerindeki role'ü okur.

```csharp
[Authorize(Roles = "Orders")]
[HttpPost("orders")]
```
