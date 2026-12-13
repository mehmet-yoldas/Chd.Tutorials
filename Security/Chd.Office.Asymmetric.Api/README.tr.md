# Office API (Asimetrik / RSA)

[Chd.Office.Api](../Chd.Office.Api/README.tr.md) ile aynı API. Yalnızca `Jwt` bölümü değişir: token'ları RSA **public** key ile doğrular, private key'i yoktur. Port **3368**.

`Program.cs` simetrik olanla aynı tek satırdır:

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
```

Önce [Chd.Identity.Asymmetric.Api](../Chd.Identity.Asymmetric.Api/README.tr.md) başlatılmalı: `Security/keys/public.xml` dosyasını o oluşturur. Key yolu göreli olduğu için bu API'yi kendi klasöründen başlatın.

[English](README.md)
