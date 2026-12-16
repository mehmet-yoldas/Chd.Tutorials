# Chd Identity Server

Bu ekran `service_authorization_db` içindeki satırları düzenler. Şema ve başlangıç satırları `Library.Security.IdentityServer` migration'larıdır. `AddMigration` bunları eğitimdeki PostgreSQL sunucusuna uygular (port 3333).

`EntityGenerator.bat`, bu veritabanından `Entities` klasörüne `ServiceAuthorizationDBContext` üretir. API bu entity'leri okur ve düzenler.

[English](README.md)

## Açmak

`Chd.Tutorials.Launcher` ile **10**'u seçin. Docker Desktop açık olmalıdır. Launcher PostgreSQL'i başlatır.

| Ne | Adres |
|---|---|
| Chd Identity Server | http://localhost:3365 |
| Kimlik API | http://localhost:3364 |
| Ofis kapıları | http://localhost:3363 |

Parola adın aynısıdır. Uygulama `Office`. `admin` her sayfayı açar. `selman` Orders, `selim` Payroll, `taha` Supplies. `munibe` Notices satırlarını görür, ekleyemez ve değiştiremez. Ofis kapıları token için `POST /TokenBuilder/login` çağırır. Burada bir kullanıcı ekleyin veya bir rolü değiştirin, sonra ofis ekranında yeniden girin.

## Bu demoda kullanılan kütüphaneler

API projesi [Chd.Security](https://www.nuget.org/packages/Chd.Security) ve [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) paketlerine başvurur. Ayrıca `Chd.Common` paketini de listeler; bu projenin kodunda `Chd.Common` türü kullanılmıyor.

### Bu demoda Chd.Security

**Nerede bağlanıyor?** `Program.cs` JWT işlemlerini tek çağrıyla kaydeder, ardından ara katmanları açar:

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
// ...
app.UseAuthentication();
app.UseAuthorization();
```

Çağrı `appsettings.json` içindeki `Jwt` bölümünü okur. Burada simetrik moddadır; yani token'ı imzalayan ortak secret doğrulamada da kullanılır:

```json
"Jwt": {
  "Key": "<ortak secret>",
  "Issuer": "http://localhost:3364/TokenBuilder/login",
  "Audience": "http://localhost:3364/TokenBuilder/login",
  "Mode": "Symmetric"
}
```

**Bu demoda ne yapıyor?** `TokenBuilderController` giriş uç noktasıdır, `POST /TokenBuilder/login`. Kullanıcıyı ve uygulamayı veritabanında bulur, sonra kütüphanenin `ITokenService` servisinden kullanıcının rolleri ve uygulamanın bilet süresiyle token üretmesini ister:

```csharp
public TokenBuilderController(ServiceAuthorizationDBContext db, ITokenService tokens) { ... }

[AllowAnonymous]
[HttpPost("login")]
public string Login(UserModel userModel)
{
    // ... kullanıcıyı, uygulamayı ve rolleri veritabanından bulur ...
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

`UserModel`, `UserDTO` ve `ITokenService` `Chd.Security`'den gelir. Dönen token'ı ofis API'si doğrular, bkz. [Chd.Office.Api](../Chd.Office.Api/README.tr.md#api-ne-çağırır).

**Çalışırken görmek için.** Menü **10**'u çalıştırın ve ofis ekranında (http://localhost:3363) `admin` kullanıcısı ve `admin` parolasıyla girin. Ekran token'ını bu uç noktadan alır; açılan kapılar burada saklanan rollere göre belirlenir.

### Bu demoda Chd.Migrations

**Nerede bağlanıyor?** `Program.cs`, bu assembly'deki migration'ları `MigratedConnection` adlı PostgreSQL bağlantısına uygular:

```csharp
builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "MigratedConnection");
```

**Bu demoda ne yapıyor?** Migration'lar `Migrations` klasöründeki FluentMigrator sınıflarıdır. `ShemaChanges_V1.cs` tabloları oluşturur (sürümler 1, 2 ve 4–8), `DataChanges_V1.cs` başlangıç satırlarını ekler (sürümler 1000000–1000004: kimlik doğrulama türleri, kullanıcılar, roller, uygulama ve bağlantıları):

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

`IdentityDatabase.cs` içindeki iki küçük yardımcı bunu çevreler. `EnsureAsync`, migration'lar var olan bir veritabanı istediği için `service_authorization_db` yoksa onu oluşturur. `WaitForUserTable` `user` tablosu için en çok 30 saniye bekler; tablo hiç görünmezse `Chd.Migrations did not create the user table.` hatasını verir.

**Çalışırken görmek için.** Menü **10**'u çalıştırın. İlk açılışta veritabanı oluşur ve migration'lar uygulanır. Chd Identity Server ekranı (http://localhost:3365) ardından seed migration'ının eklediği kullanıcıları ve rolleri listeler.
