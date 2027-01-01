# Nesne deposu

Bu demo, [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) kütüphanesini S3 uyumlu MinIO üzerinde nesne deposu olarak gösterir. Görsel, yükleme stream'i üzerinde istenen biçime, boyut sınırına ve ölçüye getirilir; tek bir orijinalden her boyutta ve oranda sunulur. Değiştirilen dosyanın önceki sürümü saklanır, silinen dosya geri alınabilir, aynı çağrılar gerektiğinde dosya sunucusuna yazar. Ekran giriş gerektirmez; MinIO konsolu gerektirir.

[English](README.md)

## Açılış

Docker Desktop açıkken `Chd.Tutorials.Launcher` çalıştırın ve **4** seçin.

| Ne | Adres |
|---|---|
| Nesne deposu | http://localhost:3349 |
| API | http://localhost:3348 |
| MinIO API | http://localhost:3340 |
| MinIO konsolu | http://localhost:3341 |

Konsol kullanıcı adı `minioadmin`, şifre `minioadmin`, bucket `gallery`.

`Program.cs` yalnızca `app.UseMinIO()` çağırır. Bu, `appsettings.json` içindeki `Minio` bölümünü okur.

## Ekranda çalışan çağrılar

**Where** listesi kütüphane çağrısıdır:

| Where | Çağrı |
|---|---|
| Image pipeline, tek dosya | `ImageUtils.SimpleUpload`, klasör `images/` |
| Image pipeline, birden çok dosya | `ImageUtils.Upload`, prefix ile |
| File as stored | `FileUtils.Upload`, klasör `videos/` veya `files/` |
| Image on the local folder | `ImageUtils.UploadImageToFileServer` |
| File on the local folder | `FileUtils.UploadToFileServer` |

Resim hattı ve yerel resim klasörü format (Auto, JPEG, PNG, WebP), en fazla KB, genişlik, yükseklik, yüzde, density, depth ve en-boy oranını yok sayma alır. Formatı **Auto** bırakıp bir ekran görüntüsü yükleyin: saydamlık içermeyen bir PNG, JPEG karşılığından on kata kadar ağır olabilir. Kütüphane bu dosyayı JPEG olarak saklar, PNG'yi yalnızca gerçekten saydamlık olan görsellerde korur. Kartta görünen saklanan boyut kazancı gösterir; sizin bir ayar yapmanıza gerek kalmaz.

MinIO'daki resmin boyut düğmeleri `ImageUtils.Get` çağırır:

| Düğme | Argüman |
|---|---|
| Original | `FileUtils.Get` |
| 50% | `percentage: 50` |
| 320×180 | `width: 320`, `height: 180` |
| 16:9 | `aspectRatio: "16/9"` |
| Square | `width: 240`, `height: 240`, `ignoreAspectRatio: true` |

`ImageUtils.Get` bir nesnenin her dönüştürülmüş okumasını 20 saniye önbellekte tutar. Önbellek anahtarı boyutu ve dönüşümü de içerdiği için her boyut ayrı önbelleğe alınır. Nesne değiştirildiğinde veya silindiğinde o dosyanın önbellekteki kayıtları temizlenir.

**Replace**, `FileUtils.Update` çağırır. Eski nesne `updated/` altında kalır. **Keep a copy**, `FileUtils.Delete` çağırır ve nesneyi `deleted/` altında bırakır. **Delete permanently**, `FileUtils.Remove` çağırır; kopya kalmaz. Previous copies bölümünde yalnız kalıcı silme vardır; bir kopyayı silmek yeni bir `deleted/` klasörü açmaz. Yerel dosyayı kaldırmak o dosyayı siler; kütüphanenin dosya sunucusu klasörü için silme metodu yoktur.

Yerel klasör `ObjectStorage/Chd.Gallery.Api/file-server`.

## Elle çalıştırma

```bash
docker compose -f ObjectStorage/Chd.Gallery.Api/docker-compose.yml up -d
dotnet run --project ObjectStorage/Chd.Gallery.Api --urls http://localhost:3348
npm run dev --prefix ObjectStorage/chd.gallery.web
```

`appsettings.json`: `Host` `localhost:3340`, `AccessKey` ve `SecretKey` `minioadmin`, `BucketName` `gallery`.
