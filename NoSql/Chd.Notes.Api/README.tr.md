# Notlar

Bu demo, [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) ile bir API'nin MongoDB'ye tek kayıtla bağlanmasını gösterir. `AddMongoDB()` `MongoDB` bölümünü okur; paylaşılan tek bir istemciyi ve `IMongoDatabase` örneğini DI container'a kaydeder. Controller, `IMongoDatabase`'i constructor'da istemesi yeterlidir; sürücünün tüm API'si elindedir. Yeni alanlar migration gerektirmez. Ekran giriş gerektirmez.

[English](README.md)

## Aç

Docker Desktop'ı başlatın, `Chd.Tutorials.Launcher`'ı çalıştırın ve **5**'i seçin.

| Ne | Adres |
|---|---|
| Notlar | http://localhost:3351 |
| API | http://localhost:3350 |
| MongoDB | localhost:3342 |

Kullanıcı `mongoadmin`, şifre `mongoadmin`, veritabanı `notes`, koleksiyon `Note`.

`Program.cs` yalnızca `builder.Services.AddMongoDB()` çağırır. Bu çağrı, API proje klasöründeki `appsettings.json` içindeki `MongoDB` bölümünü okur.

## Ekranın çalıştırdığı çağrılar

`AddMongoDB` bağlantı metnini oluşturur, `MongoClient` ve `IMongoDatabase` örneklerini singleton olarak kaydeder. `NotesController`, `IMongoDatabase`'i constructor injection ile alır ve `Note` koleksiyonunu bir kez açar:

```csharp
public NotesController(IMongoDatabase database)
{
    _notes = database.GetCollection<Note>(nameof(Note));
}
```

| Düğme | Sürücü çağrısı |
|---|---|
| InsertOne | `_notes.InsertOneAsync(note)` |
| ReplaceOne | `_notes.ReplaceOneAsync(item => item.Id == id, note)` |
| DeleteOne | `_notes.DeleteOneAsync(item => item.Id == id)` |

Liste `_notes.Find(FilterDefinition<Note>.Empty)` çağırır.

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

`AddMongoDB`, `appsettings.json` dosyasını geçerli klasörden okur. API'yi `NoSql/Chd.Notes.Api` klasöründen çalıştırın. Visual Studio ve launcher bunu zaten yapar. `Host` `localhost`, `Port` `3342`, `UserName` ve `Password` `mongoadmin`, `Database` `notes`.
