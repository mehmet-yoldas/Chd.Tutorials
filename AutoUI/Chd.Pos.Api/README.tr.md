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
  -> GenericRepository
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

### Metadata uç noktası

```bash
# Tüm entity metadata'larını getir
curl http://localhost:5218/api/metadata

# Belirli bir entity metadata'sı
curl http://localhost:5218/api/metadata/ProductDto
```

### Ürün uç noktaları

```bash
# Tüm ürünleri getir
curl http://localhost:5218/api/products

# Tek ürün getir
curl http://localhost:5218/api/products/1

# Yeni ürün ekle
curl -X POST http://localhost:5218/api/products \
  -H "Content-Type: application/json" \
  -d '{
    "name": "iPhone 15",
    "price": 999.99,
    "cost": 800.00,
    "stock": 50,
    "categoryId": 1
  }'

# Ürün güncelle
curl -X PUT http://localhost:5218/api/products/1 \
  -H "Content-Type: application/json" \
  -d '{
    "id": 1,
    "name": "iPhone 15 Pro",
    "price": 1199.99,
    "cost": 900.00,
    "stock": 45,
    "categoryId": 1
  }'

# Ürün sil
curl -X DELETE http://localhost:5218/api/products/1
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

### Program.cs

```csharp
var builder = WebApplication.CreateBuilder(args);

// DbContext
builder.Services.AddDbContext<PosDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Generic Repository
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

// Controllers
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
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

### 2. Kategori Yönetimi

```bash
# Kategori ekle
curl -X POST http://localhost:5218/api/categories \
  -H "Content-Type: application/json" \
  -d '{"name": "Elektronik", "description": "Elektronik cihazlar"}'

# Kategorileri listele
curl http://localhost:5218/api/categories
```

### 3. Satış Oluşturma

```bash
# Satış ekle
curl -X POST http://localhost:5218/api/sales \
  -H "Content-Type: application/json" \
  -d '{
    "customerId": 1,
    "items": [
      {"productId": 1, "quantity": 2, "unitPrice": 999.99},
      {"productId": 2, "quantity": 1, "unitPrice": 49.99}
    ],
    "paymentMethod": "Kredi Kartı"
  }'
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
