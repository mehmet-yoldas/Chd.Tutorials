# Chd.Pos — AutoUI ile çalışan satış uygulaması

Bu demo, bir form veya grid'i React tarafında elle çoğaltmak yerine, C# modelindeki metadata'nın API ve ekrana dönüştürülmesini gösterir.

Ürün eklemesi yapmak, kategoriyi seçmek, tabloyu filtrelemek veya kaydı düzenlemek; `Chd.AutoUI` için ayrı bir demo ekranı değil, normal iş akışının kendisidir. Aynı DTO hem Swagger'daki alan kaynağı hem form alanları hem de grid sütunları için kullanılır.

## Bu uygulamada neyi kazanırız?

- Ürün, kategori, müşteri ve tedarikçi ekranlarını ayrı React bileşenleri olarak değil, tek metadata modelinden açar.
- Form ve tablo kurallarının C# tarafında tutulmasını sağlar: etiket, zorunlu alan, sütun sırası ve veri tipi.
- Giriş, JWT, kullanıcı ve rol yönetimini `IUserTokenProvider` üzerinden örnekler.
- PostgreSQL, EF Core migration'ları ve örnek verileri Docker ile birlikte çalıştırır.
- Önbellekleme, loglama ve eşleme gibi CHD özelliklerini bir POS uygulamasında bir araya getirir.

## Ekrandan veritabanına

Bir örnek üzerinde izlenebilecek çağrı yolu:

```text
Ürün sayfasındaki form
  -> React metadata bileşeni
  -> /api/metadata ve CRUD endpointleri
  -> PostgreSQL
```

Ürün DTO'sunda bir alan eklemek API'yi ve grid/form tanımını tek uygulama için değiştirmelidir. Bu demo bunun aksine çalışan bir örnektir: metadata API tarafından yayınlanır ve React paketi bunu form/grid'e dönüştürür.

## Demo girişleri

Visual Studio'da `Chd.Demo.Launcher`'ı başlangıç projesi yapın ve **Chd Auto UI** seçeneğini açın.

| Kullanıcı | Şifre | Ne görecek? |
|---|---|---|
| Admin | test | Tam yetkili yönetim ekranları |
| Manager | test | Yönetici yetkileri |
| User | test | Kullanıcı yetkileri |

Ekran: `http://localhost:4000`
API: `http://localhost:5218`
Swagger: `http://localhost:5218/swagger`

Docker Desktop açık değilse demo veritabanı ve Redis hazırlayamaz.

## Elle başlatma

API'yi tek başına çalıştırmak için:

```powershell
cd AutoUI/Chd.Pos.Api
dotnet run
```

React uygulamasını yerel çalışan pakete bağlamak için:

```powershell
cd AutoUI/chd.pos.web
npm install
npm run dev
```

## Proje yapısı

- `Chd.Pos.Api`: API, metadata ve CRUD uç noktaları.
- `chd.pos.web`: React arayüzü; form ve tabloları API'den gelen metadata'ya göre oluşturur.
- `Chd.Pos.Core`: iş modelleri ve DTO'lar.

## Geliştirme ortamı

- .NET 8 SDK
- Node.js 18 veya üzeri
- PostgreSQL ve Redis için Docker Desktop

Günlük kullanımda `Chd.Demo.Launcher` projesini başlatıp **Chd Auto UI** seçeneğini açın. Elle başlatma adımları yukarıdaki [Elle başlatma](#elle-başlatma) bölümündedir.

## Kullanım

Arayüzü `http://localhost:4000` adresinde açın. Ürün, kategori, müşteri ve tedarikçi kayıtlarını ekleyip düzenleyebilir, silebilir ve listelerde arama yapabilirsiniz. Form alanları ve tablo sütunları API'nin yayımladığı metadata'ya göre oluşur.

## API uç noktaları

`UseAutoUI<AuthenticationTokenProvider>` şu uçları açar: `GET /api/metadata`, `GET /api/metadata/{entityName}`, `GET /api/me`, `POST /api/account/login`.

Ürün kayıtları `ProductsController` içindedir:

```csharp
[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    [HttpGet]
    public async Task<List<ProductDto>> GetAll()
    {
        var products = await _context.Products
            .Include(p => p.Category)
            .AsNoTracking()
            .ToListAsync();

        return products.Select(p =>
        {
            ProductDto dto = p;
            dto.CategoryName = p.Category?.Name;
            return dto;
        }).ToList();
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create([FromBody] ProductDto dto)
    {
        Product product = dto;
        product.Id = 0;
        product.CreatedAt = DateTime.UtcNow;
        _context.Products.Add(product);
        await _context.SaveChangesAsync();
        dto.Id = product.Id;
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, dto);
    }
}
```

## Veritabanı şeması

```sql
-- Products (Ürünler)
CREATE TABLE "Products" (
    "Id" integer PRIMARY KEY,
    "Name" varchar(200),
    "Barcode" varchar(100),
    "Price" decimal(18,2),
    "Cost" decimal(18,2),
    "Stock" integer,
    "MinStock" integer,
    "CategoryId" integer,
    "CreatedDate" timestamp,
    "IsActive" boolean
);

-- Categories (Kategoriler)
CREATE TABLE "Categories" (
    "Id" integer PRIMARY KEY,
    "Name" varchar(100),
    "Description" text,
    "CreatedDate" timestamp
);

-- Customers (Müşteriler)
CREATE TABLE "Customers" (
    "Id" integer PRIMARY KEY,
    "Name" varchar(200),
    "Email" varchar(100),
    "Phone" varchar(20),
    "Address" text,
    "Balance" decimal(18,2),
    "CreatedDate" timestamp
);

-- Sales (Satışlar)
CREATE TABLE "Sales" (
    "Id" integer PRIMARY KEY,
    "CustomerId" integer,
    "TotalAmount" decimal(18,2),
    "DiscountAmount" decimal(18,2),
    "TaxAmount" decimal(18,2),
    "NetAmount" decimal(18,2),
    "PaymentMethod" varchar(50),
    "SaleDate" timestamp,
    "CreatedDate" timestamp
);

-- SaleItems (Satış Kalemleri)
CREATE TABLE "SaleItems" (
    "Id" integer PRIMARY KEY,
    "SaleId" integer,
    "ProductId" integer,
    "Quantity" integer,
    "UnitPrice" decimal(18,2),
    "DiscountAmount" decimal(18,2),
    "TotalAmount" decimal(18,2)
);
```

## DTO örnekleri

### ProductDto

```csharp
[AutoCRUD(Title = "Products", Icon = "📦", Route = "/products", Description = "Ürün yönetimi")]
[CreatePermission("Admin", "Manager")]
[UpdatePermission("Admin", "Editor")]
[DeletePermission("Admin")]
public class ProductDto
{
    [GridColumn(Order = 1, Width = 80)]
    [FormField(ReadOnly = true)]
    public int Id { get; set; }

    [GridColumn(Order = 2, Width = 200)]
    [FormField(Label = "Ürün Adı", Type = FieldType.Text, Required = true, MaxLength = 200, Order = 1)]
    public string Name { get; set; } = string.Empty;

    [GridColumn(Order = 3, Width = 150)]
    [FormField(Label = "Barkod", Type = FieldType.Text, MaxLength = 100, Order = 2)]
    public string? Barcode { get; set; }

    [GridColumn(Order = 4, Width = 120, Format = "currency")]
    [FormField(Label = "Fiyat", Type = FieldType.Number, Required = true, Order = 3)]
    public decimal Price { get; set; }

    [GridColumn(Order = 5, Width = 100)]
    [FormField(Label = "Stok", Type = FieldType.Number, Required = true, Order = 4)]
    public int Stock { get; set; }

    [GridColumn(Order = 6, Width = 150)]
    [FormField(Label = "Kategori", Type = FieldType.Select, Order = 5)]
    public int? CategoryId { get; set; }

    [GridColumn(Order = 7, Width = 150)]
    public string? CategoryName { get; set; }

    [GridColumn(Order = 8, Width = 100)]
    [FormField(Label = "Aktif", Type = FieldType.Checkbox, Order = 6)]
    public bool IsActive { get; set; }
}
```

## Yapılandırma

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=chd_pos;Username=postgres;Password=postgres"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

### IUserTokenProvider Implementation

Giriş sınıfı `Repositories/AuthenticationTokenProvider.cs` dosyasındadır. Login ucu, JWT imzası ve token üretimi `UseAutoUI` içindedir.

```csharp
using Chd.AutoUI.Extensions;
using Chd.Security.DTOs;
using Chd.Security.Models;

class AuthenticationTokenProvider : IUserTokenProvider
{
    public Task<UserDTO?> GetUserTokenInfoAsync(UserModel userDTO)
    {
        var userResultDto = new UserDTO { Roles = new(), UserName = userDTO.UserName, ExpirationSecond = 50000000 };
        if (userDTO.Password != "test")
            return Task.FromResult<UserDTO?>(null);

        switch (userDTO.UserName)
        {
            case "Admin":
                userResultDto.Roles.AddRange(new List<string> { "User", "Admin" });
                break;
            case "Manager":
                userResultDto.Roles.AddRange(new List<string> { "User", "Manager" });
                break;
            case "User":
                userResultDto.Roles.AddRange(new List<string> { "User" });
                break;
        }

        return Task.FromResult<UserDTO?>(userResultDto);
    }
}
```

```csharp
var app = builder.UseAutoUI<AuthenticationTokenProvider>(typeof(ProductDto).Assembly);
```

## Örnek kullanım senaryoları

### 1. Ürün Ekleme

1. Web arayüzünde "Products" menüsüne tıklayın
2. "Create" butonuna tıklayın
3. Formu doldurun:
   - Name: "Samsung Galaxy S24"
   - Barcode: "8806094123456"
   - Price: 899.99
   - Cost: 750.00
   - Stock: 30
   - Category: "Elektronik"
4. "Save" butonuna tıklayın
5. Grid'de yeni ürünü görün

### 2. Kategori yönetimi

Kayıt `CategoriesController` içindedir:

```csharp
[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll()
    {
        var categories = await _context.Categories.AsNoTracking().ToListAsync();
        return Ok(categories.Select(c => (CategoryDto)c).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<CategoryDto>> Create(CategoryDto dto)
    {
        Category category = dto;
        category.Id = 0;
        category.CreatedAt = DateTime.UtcNow;
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        dto.Id = category.Id;
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, dto);
    }
}
```

## Performans

Bu README'de sabit yanıt süresi veya eşzamanlı kullanıcı sayısı iddiasında bulunmuyoruz. Sonuçlar kullanılan donanıma, veri miktarına ve çalışma ortamına bağlıdır; yük testi için depodaki `Chd.LoadTests` projesini kullanın.

## Kullanılan teknolojiler

### Sunucu tarafı
- .NET 8.0
- ASP.NET Core Web API
- Entity Framework Core 8.0.11
- PostgreSQL (Npgsql 8.0.11)
- Chd.AutoUI ve Chd.AutoUI.EF

### Arayüz
- React 18.2.0
- TypeScript 5.3.3
- Vite 5.1.5
- Axios 1.6.7
- React Router 6.22.0

### Dağıtım ve izleme
- Docker (PostgreSQL container)
- Swagger/OpenAPI

## Bu demoda kullanılan kütüphaneler

POS projeleri şu Chd paketlerine başvurur: `Chd.Pos.Core` içinde [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) 10.0.8 ve [Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn); `Chd.Pos.Api` içinde [Chd.Logging](https://www.nuget.org/packages/Chd.Logging), [Chd.Caching](https://www.nuget.org/packages/Chd.Caching) ve [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations). [Chd.Security](https://www.nuget.org/packages/Chd.Security) doğrudan eklenmemiştir; türleri Chd.AutoUI üzerinden gelir. Her kütüphanenin aşağıda kendi alt bölümü vardır. Burada gösterilen `Program.cs`, `Chd.Pos.Api` içindeki gerçek dosyadır.

### Bu demoda Chd.AutoUI

**Nerede bağlanıyor?** `Program.cs` tek çağrı yapar. `ProductDto`'nun bulunduğu assembly'yi tarar ve girişi `AuthenticationTokenProvider` sınıfından alır:

```csharp
var app = builder.UseAutoUI<AuthenticationTokenProvider>(typeof(ProductDto).Assembly);
```

**Bu demoda ne yapıyor?** `Chd.Pos.Core/DTOs/PosDTOs.cs` içindeki dört DTO (`ProductDto`, `CategoryDto`, `CustomerDto`, `SupplierDto`) `[AutoCRUD]` taşır. `ProductDto` ayrıca kimin ekleyip güncelleyip silebileceğini belirtir; her özellik de grid ve formda nasıl görüneceğini söyler:

```csharp
[AutoCRUD(Title = "Products", Icon = "shopping-bag", Route = "/products", Description = "Manage your product inventory")]
[CreatePermission("Admin", "Manager")]
[UpdatePermission("Admin", "Editor")]
[DeletePermission("Admin")]
[MapTo(typeof(Product))]
public partial class ProductDto
{
    [GridColumn(Order = 2, Width = 200)]
    [FormField(Label = "Product Name", Type = FieldType.Text, Required = true, MaxLength = 100, Placeholder = "Enter product name", Order = 1)]
    public string Name { get; set; } = string.Empty;
    // ...
}
```

Metadata uç noktaları ve React ekranı bu özniteliklerden gelir.

**Çalışırken görmek için.** Menü **1**'i çalıştırın ve http://localhost:4000 adresini açın. Ürünler, Kategoriler, Müşteriler ve Tedarikçiler sayfaları özniteliklerden çizilir. Aynı tanımı JSON olarak görmek için http://localhost:5218/api/metadata adresini açın.

### Bu demoda Chd.Security

**Nerede bağlanıyor?** `Repositories/AuthenticationTokenProvider.cs` `UserDTO` üretir. Parola `test` kabul edilir. `Admin` User ve Admin, `Manager` User ve Manager, `User` ise User rolünü alır.

**Bu demoda ne yapıyor?** `UserModel` giriş isteğidir, `UserDTO` ise cevaptır: kullanıcı adı, roller ve token'ın ömrü. Token'ın kendisi sizin yerinize üretilir. Burada döndürülen roller, `[CreatePermission]`, `[UpdatePermission]` ve `[DeletePermission]` ile karşılaştırılan rollerdir.

**Çalışırken görmek için.** Menü **1**'i çalıştırın ve `Admin`, `Manager` ya da `User` olarak `test` parolasıyla girin; gördüğünüz düğmeler rollere göre değişir.

### Bu demoda Chd.Mapping.Roslyn

**Nerede bağlanıyor?** `Chd.Pos.Core` paketi ekler ve her DTO, `[MapTo]` ile işaretlenmiş `partial` bir sınıftır:

```csharp
[MapTo(typeof(Product))]
public partial class ProductDto
```

**Bu demoda ne yapıyor?** Projede DTO ile entity arasında elle yazılmış bir dönüşüm yoktur. Controller'lar birini ötekine atar; atama proje derlenirken üretilir:

```csharp
ProductDto dto = p;                 // ProductsController.GetAll: entity'den DTO'ya
Product product = dto;              // ProductsController.Create: DTO'dan entity'ye
Customer customer = dto;            // CustomersController.Create
```

Aynı kalıp `Category`, `Customer` ve `Supplier` için kendi controller'larında da kullanılır.

**Çalışırken görmek için.** `Chd.Pos.Core` içinde `implicit operator` arayın: yoktur. Ürünler sayfasında bir ürün ekleyin; controller, kaydetmeden önce gelen DTO'yu `Product product = dto;` ile `Product`'a çevirir.

### Bu demoda Chd.Logging

**Nerede bağlanıyor?** `Program.cs` log klasörünü oluşturur ve uygulama kurulduktan sonra logger'ı bir kez açar:

```csharp
Directory.CreateDirectory("logs");
app.UseLogger();
```

`appsettings.json` uygulamanın adını, dosyayı ve Graylog adresini (port 3335) verir:

```json
"LogConfig": {
  "ApplicationName": "Chd.Pos",
  "Server": "localhost",
  "Port": "3335",
  "Path": "logs/chd-pos.txt",
  "PathFormat": "logs/chd-pos-.txt"
}
```

**Bu demoda ne yapıyor?** `[Logged]` özniteliği `ProductsController`'ın beş eyleminin hepsindedir: liste, tek kayıt, ekleme, güncelleme ve silme. Liste eylemi şöyledir:

```csharp
[HttpGet]
[Logged]
[Cache(30, "products")]
public async Task<List<ProductDto>> GetAll()
```

Diğer controller'lar `[Logged]` kullanmaz.

**Çalışırken görmek için.** Menü **1**'i çalıştırın, Ürünler sayfasını açın ve `AutoUI/Chd.Pos.Api` içindeki `logs` klasörüne bakın. Orada `chd-pos<tarih>.txt` gibi bir dosya yazılır ve her ürün çağrısı içinde görünür. Graylog olayları yukarıdaki yapılandırmaya göre 3335 numaralı porta gönderilir.

### Bu demoda Chd.Caching

**Nerede bağlanıyor?** `Program.cs` Redis'i bir kez açar, adresi `appsettings.json` verir:

```csharp
app.UseRedis();
```

```json
"Redis": { "Url": "localhost:3334" }
```

**Bu demoda ne yapıyor?** `ProductsController.GetAll` ürün listesini `products` anahtarıyla 30 saniye önbelleğe alır. Ekleme, güncelleme ve silme bu anahtarı temizler:

```csharp
[HttpGet]
[Logged]
[Cache(30, "products")]
public async Task<List<ProductDto>> GetAll() { ... }

[HttpPost]
[Logged]
[UnCache("products")]
public async Task<ActionResult<ProductDto>> Create([FromBody] ProductDto dto) { ... }
```

`Update` ve `Delete` da aynı `[UnCache("products")]` özniteliğini taşır.

**Çalışırken görmek için.** `GET http://localhost:5218/api/products` adresini 30 saniye içinde iki kez çağırın. `Fetching all products.` konsol satırını yalnızca ilk çağrı yazar; ikinci çağrı metodu çalıştırmadan Redis'ten cevaplanır. Bir ürün ekleyin ya da düzenleyin ve yeniden çağırın: anahtar temizlendiği için satır yine görünür.

### Bu demoda Chd.Migrations

**Nerede bağlanıyor?** `Program.cs`, API assembly'sindeki migration'ları `DefaultConnection` ile belirtilen PostgreSQL veritabanına (`chd_pos`) uygular:

```csharp
builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "DefaultConnection");
```

**Bu demoda ne yapıyor?** Chd migration'ları `Chd.Pos.Api/Migrations/Chd/` içindeki FluentMigrator sınıflarıdır. `SchemaChanges1.cs` tabloları oluşturur, `DataChanges1.cs` örnek tedarikçileri, kategorileri, müşterileri ve ürünleri ekler:

```csharp
[Migration(1, "Mehmet Yoldaş")]
public class SchemaChanges1 : Migration
{
    public override void Up()
    {
        Create.Table("Suppliers")
            .WithColumn("Id").AsInt32().PrimaryKey().Identity()
            .WithColumn("Name").AsString(100).NotNullable()
            // ...
    }
}
```

Bundan önce `PosDatabaseBootstrap.EnsureAsync` çalışır. PostgreSQL ve Redis çalışmıyorsa Docker ile başlatır, `chd_pos` veritabanı yoksa oluşturur; böylece migration'ların üzerinde çalışacağı bir veritabanı olur. `Migrations` klasöründe Chd dosyalarının yanında EF Core migration dosyaları da vardır; `Program.cs` yukarıdaki Chd kaydını çalıştırır.

**Çalışırken görmek için.** Menü **1**'i temiz bir makinede çalıştırın. İlk açılış `chd_pos` veritabanını oluşturur ve örnek ürünlerle doldurur; Ürünler sayfası boş gelmez.

## Sorun giderme

### Veritabanı güncelleme hatası

Önce API'nin kullandığı bağlantı dizesini ve veritabanı sunucusunun durumunu doğrulayın. Ardından hata iletisindeki migration adımını inceleyin. Veritabanını silip yeniden oluşturmak mevcut verileri kaybettirebilir; bu işlemi yalnızca geliştirme veritabanında ve yedek aldıktan sonra yapın.

### Port Çakışması

```bash
# API portunuzu değiştirin
# launchSettings.json -> applicationUrl

# Frontend portunuzu değiştirin
# vite.config.ts -> server.port
```

### CORS Hatası

Program.cs'de CORS yapılandırmasını kontrol edin:
```csharp
app.UseCors();
```

## Lisans

MIT License

## Katkıda bulunma

1. Fork yapın
2. Feature branch oluşturun
3. Commit edin
4. Push edin
5. Pull Request açın

## İngilizce sürüm

Uygulamanın İngilizce açıklaması için [README.md](README.md) dosyasına bakın.
