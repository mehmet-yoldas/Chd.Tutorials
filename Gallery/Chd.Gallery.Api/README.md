# Gallery

A [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) demo. Upload a photo and the stored file is already smaller. Open it at another size, replace it without losing the previous one, or write the same file to a folder when MinIO is not what you have today. The gallery screen has no login. The MinIO console does.

English readers of the repository README continue here. The Turkish page is [README.tr.md](README.tr.md).

## Open it

Start Docker Desktop, run `Chd.Demo.Launcher`, and choose **4**.

| What | Address |
|---|---|
| Gallery | http://localhost:3349 |
| API | http://localhost:3348 |
| MinIO API | http://localhost:9010 |
| MinIO console | http://localhost:9011 |

Console user `minioadmin`, password `minioadmin`, bucket `gallery`.

`Program.cs` calls `app.UseMinIO()`. That reads the `Minio` section in `appsettings.json`.

## What the screen runs

The **Where** list is the library call:

| Where | Call |
|---|---|
| Image pipeline, one file | `ImageUtils.SimpleUpload` into `images/` |
| Image pipeline, several files | `ImageUtils.Upload` with the prefix |
| File as stored | `FileUtils.Upload` into `videos/` or `files/` |
| Image on the local folder | `ImageUtils.UploadImageToFileServer` |
| File on the local folder | `FileUtils.UploadToFileServer` |

Image pipeline and the local image folder take format (Auto, JPEG, PNG, WebP), max KB, width, height, percent, density, depth, and ignore-aspect-ratio. Auto keeps a PNG that has transparency and turns a PNG without transparency into JPEG.

On a MinIO picture the size buttons call `ImageUtils.Get`:

| Button | Arguments |
|---|---|
| Original | `FileUtils.Get` |
| 50% | `percentage: 50` |
| 320×180 | `width: 320`, `height: 180` |
| 16:9 | `aspectRatio: "16/9"` |
| Square | `width: 240`, `height: 240`, `ignoreAspectRatio: true` |

`ImageUtils.Get` keeps the first transformed read of an object for 20 seconds, so a second size within that time can still show the first result.

**Replace** calls `FileUtils.Update`. The previous object is kept under `updated/`. **Keep a copy** calls `FileUtils.Delete` and leaves the object under `deleted/`. **Delete permanently** calls `FileUtils.Remove` and leaves nothing. Previous copies only offer the permanent delete, so removing a copy does not create another `deleted/` folder. Removing a local file deletes that file; the library has no delete method for the file-server folder.

The local folder is `Gallery/Chd.Gallery.Api/file-server`.

## Run it yourself

```bash
docker compose -f Gallery/Chd.Gallery.Api/docker-compose.yml up -d
dotnet run --project Gallery/Chd.Gallery.Api --urls http://localhost:3348
npm run dev --prefix Gallery/chd.gallery.web
```

`appsettings.json`: `Host` is `localhost:9010`, `AccessKey` and `SecretKey` are `minioadmin`, `BucketName` is `gallery`.
