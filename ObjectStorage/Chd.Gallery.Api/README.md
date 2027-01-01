# Object storage

This demo shows [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) as object storage on S3-compatible MinIO. Images are processed on the upload stream to the requested format, size limit, and dimensions, then served from a single original at any size or ratio. Replacements keep the previous version, deletions remain recoverable, and the same calls write to a file server when needed. The screen requires no login; the MinIO console does.

[Türkçe](README.tr.md)

## Open it

Start Docker Desktop, run `Chd.Tutorials.Launcher`, and choose **4**.

| What | Address |
|---|---|
| Object storage | http://localhost:3349 |
| API | http://localhost:3348 |
| MinIO API | http://localhost:3340 |
| MinIO console | http://localhost:3341 |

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

Image pipeline and the local image folder take format (Auto, JPEG, PNG, WebP), max KB, width, height, percent, density, depth, and ignore-aspect-ratio. Leave the format on **Auto** and upload a screenshot: a PNG without transparency can weigh up to ten times its JPEG equivalent, so the library stores it as JPEG and keeps PNG only where transparency is real. The stored size on the card shows the saving, with no setting to touch.

On a MinIO picture the size buttons call `ImageUtils.Get`:

| Button | Arguments |
|---|---|
| Original | `FileUtils.Get` |
| 50% | `percentage: 50` |
| 320×180 | `width: 320`, `height: 180` |
| 16:9 | `aspectRatio: "16/9"` |
| Square | `width: 240`, `height: 240`, `ignoreAspectRatio: true` |

`ImageUtils.Get` caches each transformed read of an object for 20 seconds. The cache key includes the size and the transformation, so each size is cached on its own. Replacing or deleting the object clears the cached entries of that file.

**Replace** calls `FileUtils.Update`. The previous object is kept under `updated/`. **Keep a copy** calls `FileUtils.Delete` and leaves the object under `deleted/`. **Delete permanently** calls `FileUtils.Remove` and leaves nothing. Previous copies only offer the permanent delete, so removing a copy does not create another `deleted/` folder. Removing a local file deletes that file; the library has no delete method for the file-server folder.

The local folder is `ObjectStorage/Chd.Gallery.Api/file-server`.

## Run it yourself

```bash
docker compose -f ObjectStorage/Chd.Gallery.Api/docker-compose.yml up -d
dotnet run --project ObjectStorage/Chd.Gallery.Api --urls http://localhost:3348
npm run dev --prefix ObjectStorage/chd.gallery.web
```

`appsettings.json`: `Host` is `localhost:3340`, `AccessKey` and `SecretKey` are `minioadmin`, `BucketName` is `gallery`.
