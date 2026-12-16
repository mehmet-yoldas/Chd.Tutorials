# Chd Identity API (Asimetrik / RSA)

[Chd.Identity.Api](../Chd.Identity.Api/README.tr.md) ile aynı API; ancak token ortak bir secret yerine RSA private key ile imzalanır. Port **3367**.

`Security/keys/` klasöründe proje F5 ile hemen çalışsın diye yalnızca demo için bir anahtar çifti (`private.xml` ve `public.xml`) repoda durur; dosyalar yoksa API ilk açılışta `TokenService.GenerateRsaKeys` ile onları oluşturur. Bu anahtarlar yalnızca hızlı test içindir; gerçek ortamda kendi anahtarınızı üretin ve private key'i asla git'e eklemeyin. Private key sadece burada kalır. Token doğrulayan servislere yalnızca `public.xml` verilir, bkz. [Chd.Office.Asymmetric.Api](../Chd.Office.Asymmetric.Api/README.tr.md).

Key yolları proje klasörüne göredir; bu yüzden bu klasörden başlatın (`dotnet run` veya Visual Studio). Simetrik API ile aynı PostgreSQL veritabanını kullanır (port 3333, launcher başlatır).

[English](README.md)

## Bu demoda kullanılan kütüphaneler

API projesi [Chd.Security](https://www.nuget.org/packages/Chd.Security) ve [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) paketlerine başvurur. Ayrıca `Chd.Common` paketini de listeler; bu projenin kodunda `Chd.Common` türü kullanılmıyor.

### Bu demoda Chd.Security

**Nerede bağlanıyor?** `Program.cs` iki anahtar yolunu `Jwt` bölümünden çözer, dosyalardan biri yoksa RSA anahtar çiftini kütüphaneyle oluşturur ve JWT işlemlerini simetrik API ile aynı çağrıyla kaydeder:

```csharp
if (!File.Exists(privateKeyPath) || !File.Exists(publicKeyPath))
{
    TokenService.GenerateRsaKeys(privateKeyPath, publicKeyPath);
}
// ...
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
```

`Jwt` bölümü asimetrik modu seçer. Yollar proje klasörüne görelidir:

```json
"Jwt": {
  "Mode": "Asymmetric",
  "Issuer": "http://localhost:3367/TokenBuilder/login",
  "Audience": "http://localhost:3367/TokenBuilder/login",
  "PrivateKeyPath": "../keys/private.xml",
  "PublicKeyPath": "../keys/public.xml"
}
```

**Bu demoda ne yapıyor?** `TokenBuilderController`, [Chd.Identity.Api](../Chd.Identity.Api/README.tr.md#bu-demoda-chdsecurity) içindekiyle aynıdır: `POST /TokenBuilder/login` kullanıcıyı ve rolleri bulur ve `ITokenService.BuildToken` çağırır. Tek fark `Mode` değeridir: token artık private key ile imzalanır ve onu yalnızca bu API tutar. [Chd.Office.Asymmetric.Api](../Chd.Office.Asymmetric.Api/README.tr.md#bu-demoda-chdsecurity) onu `public.xml` ile doğrular.

**Çalışırken görmek için.** Menü **11**'i çalıştırın ve ofis ekranında giriş yapın. 3368 numaralı portta çalışan ofis API'si private key'i olmadığı halde token'ı kabul eder.

### Bu demoda Chd.Migrations

**Nerede bağlanıyor?** Kayıt ve migration sınıfları simetrik API'dekilerle aynıdır, bkz. [Chd.Identity.Api içindeki Chd.Migrations](../Chd.Identity.Api/README.tr.md#bu-demoda-chdmigrations):

```csharp
builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "MigratedConnection");
```

**Bu demoda ne yapıyor?** Aynı şema ve seed migration'larını (`ShemaChanges_V1.cs`, `DataChanges_V1.cs`) 3333 numaralı portta aynı `service_authorization_db` veritabanına uygular. `IdentityDatabase.EnsureAsync` veritabanı yoksa oluşturur, `WaitForUserTable` ise migration'lar `user` tablosunu oluşturana kadar bekler.

**Çalışırken görmek için.** Menü **11**'i çalıştırın. http://localhost:3365 adresindeki ekran, menü 10'daki kullanıcı ve rollerin aynısını listeler.
