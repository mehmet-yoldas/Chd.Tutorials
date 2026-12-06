# Notlar

[Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) demosu. Not yeni bir alan kazanınca migration gerekmez ve bu API bunu yapmak için Mongo istemcisini yeniden kurmaz. `AddMongoDB` veritabanını `MongoDB` bölümünden açar. Kaydetme, değiştirme ve silme `GetTable<Note>()` veya `GetTable<Note>("notes")` üzerinden gider. Ekranda giriş yoktur.

Türkçe okuyanlar depo README'sinden buraya gelir. İngilizce sayfa [README.md](README.md).

## Aç

Docker Desktop'ı başlatın, `Chd.Demo.Launcher`'ı çalıştırın ve **5**'i seçin.

| Ne | Adres |
|---|---|
| Notlar | http://localhost:3351 |
| API | http://localhost:3350 |
| MongoDB | localhost:27018 |

Kullanıcı `mongoadmin`, şifre `mongoadmin`, veritabanı `notes`, koleksiyon `Note`.

`Program.cs` yalnızca `builder.Services.AddMongoDB()` çağırır. Bu çağrı, API proje klasöründeki `appsettings.json` içindeki `MongoDB` bölümünü okur.

## Ekranın çalıştırdığı çağrılar

**Çağrı** listesi kütüphane metodudur. `AddMongoDB` açılışta `ConnectionStringHelper.BuildMongoDBConnectionString` ve `ConnectionManager.RegisterMongoServer` çağırır.

| Çağrı | Ne çalışır |
|---|---|
| GetTable&lt;Note&gt;().InsertOne | `ConnectionManager.GetTable<Note>()`. Koleksiyon adı sınıf adıdır, `Note` |
| GetTable&lt;Note&gt;("notes").InsertOne | `ConnectionManager.GetTable<Note>("notes")` |

**ReplaceOne** ve **DeleteOne** notu kaydeden aynı `GetTable` yüklemesini kullanır. Liste her iki koleksiyonda `Find` çağırır.

## Kendiniz çalıştırın

```bash
docker compose -f NoSql/Chd.Notes.Api/docker-compose.yml up -d
cd NoSql/Chd.Notes.Api
dotnet run --urls http://localhost:3350
```

Başka bir terminalde:

```bash
npm run dev --prefix NoSql/chd.notes.web
```

`AddMongoDB`, `appsettings.json` dosyasını geçerli klasörden okur. API'yi `NoSql/Chd.Notes.Api` klasöründen çalıştırın. Visual Studio ve launcher bunu zaten yapar. `Host` `localhost`, `Port` `27018`, `UserName` ve `Password` `mongoadmin`, `Database` `notes`.
