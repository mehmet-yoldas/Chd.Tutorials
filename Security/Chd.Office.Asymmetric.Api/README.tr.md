# Office API (Asimetrik / RSA)

[Chd.Office.Api](../Chd.Office.Api/README.tr.md) ile aynı API. Yalnızca `Jwt` bölümü değişir: token'ları RSA **public** key ile doğrular, private key'i yoktur. Port **3368**.

`Program.cs` simetrik olanla aynı tek satırdır:

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
```

Önce [Chd.Identity.Asymmetric.Api](../Chd.Identity.Asymmetric.Api/README.tr.md) başlatılmalı: `Security/keys/public.xml` dosyasını o oluşturur. Key yolu göreli olduğu için bu API'yi kendi klasöründen başlatın.

[English](README.md)

## Bu demoda kullanılan kütüphaneler

API projesi tek bir Chd paketine başvurur: [Chd.Security](https://www.nuget.org/packages/Chd.Security).

### Bu demoda Chd.Security

**Nerede bağlanıyor?** `Program.cs` JWT doğrulamasını tek çağrıyla kaydeder ve ara katmanları açar:

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
// ...
app.UseAuthentication();
app.UseAuthorization();
```

Çağrı `appsettings.json` içindeki `Jwt` bölümünü okur. Asimetrik modda bu API'nin yalnızca public key'e ihtiyacı vardır; bu yüzden `PrivateKeyPath` yoktur:

```json
"Jwt": {
  "Mode": "Asymmetric",
  "Issuer": "http://localhost:3367/TokenBuilder/login",
  "Audience": "http://localhost:3367/TokenBuilder/login",
  "PublicKeyPath": "../keys/public.xml"
}
```

**Bu demoda ne yapıyor?** Gelen bearer token'lar `public.xml` ile doğrulanır ve token'daki roller kapıları belirler. `WorkController`, [Chd.Office.Api](../Chd.Office.Api/README.tr.md#api-ne-çağırır) ile aynı `[Authorize(Roles = "...")]` özniteliklerine sahiptir:

```csharp
[Authorize(Roles = "Orders")]
[HttpGet("orders")]
public IActionResult Orders() => Ok(OfficeWork.List("orders"));
```

Giriş, 3367 numaralı portta çalışan asimetrik kimlik API'sine yönlendirilir (`http://localhost:3367/TokenBuilder/login`), bkz. [Chd.Identity.Asymmetric.Api](../Chd.Identity.Asymmetric.Api/README.tr.md#bu-demoda-chdsecurity).

**Çalışırken görmek için.** Menü **11**'i çalıştırın ve `selman` (parola `selman`) ile girin: yalnızca Orders açılır. `admin` ile girerseniz her sayfa açılır.
