# Chd.Min.IO Reference

Detailed reference for [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO/). The package README covers installation, setup and one example each for file upload, image upload and image download.

## Contents

- [About](#about)
- [Why MinIO and Object Storage](#why-minio-and-object-storage)
- [Features](#features)
- [Registration](#registration)
- [Configuration](#configuration)
- [HTTPS and TLS](#https-and-tls)
- [Dependency Injection](#dependency-injection)
- [File Operations](#file-operations)
- [Image Operations](#image-operations)
- [Result Objects](#result-objects)
- [Image Processing Scenarios](#image-processing-scenarios)
- [Bucket Management](#bucket-management)
- [Error Handling](#error-handling)
- [Image Processing Pipeline](#image-processing-pipeline)
- [Tutorials](#tutorials)
- [Testing](#testing)
- [Best Practices](#best-practices)
- [FAQ](#faq)
- [Changelog](#changelog)
- [Acknowledgements](#acknowledgements)

## About

Chd.Min.IO is a .NET 8 and .NET 10 library for [MinIO](https://min.io/) and other S3-compatible storage. It covers file, document and image storage.

- `AddMinIO()` registers `IMinioClientFactory` for dependency injection.
- `IMinioClientFactory` can be mocked in unit tests.
- The older `UseMinIO()` still works and is required by the static `FileUtils` and `ImageUtils`.

It is used for user uploads, SaaS applications and media sites.

## Why MinIO and Object Storage

### Limits of other storage

| Storage | Limits |
|---------|--------|
| Local file system (NTFS, ext4) | ❌ No built-in replication or redundancy<br>❌ Hard to scale horizontally<br>❌ Tied to one server<br>❌ Backup and disaster recovery are manual<br>❌ No native CDN integration |
| Network shares (SMB, NFS) | ❌ Poor performance over a WAN<br>❌ Single point of failure<br>❌ Limited concurrent access<br>❌ Complex permission management |
| Azure Blob Storage | ⚠️ Azure only<br>⚠️ Egress fees<br>⚠️ Complex pricing<br>✅ Good SDK support |
| AWS S3 | ⚠️ AWS only<br>⚠️ Egress costs for large downloads<br>⚠️ Bills can be hard to predict<br>✅ Widely used and reliable |
| Google Cloud Storage | ⚠️ Google Cloud only<br>⚠️ Similar pricing concerns<br>⚠️ Smaller ecosystem than AWS |
| HP Cloud Object Storage | ⚠️ Aimed at enterprises, complex setup<br>⚠️ Limited community support<br>⚠️ Proprietary APIs |

### What MinIO offers

MinIO is open-source, S3-compatible object storage.

1. Free and open source. No license fees. It can run on your own hardware or in the cloud.
2. S3-compatible API. AWS SDKs and existing S3 code work with it, and data can move to or from AWS S3.
3. Self-hosted. Example for 1 TB of storage and 500 GB of transfer per month:

| Provider | Monthly cost (USD) |
|----------|-------------------|
| AWS S3 | ~$60-120 |
| Azure Blob (Hot) | ~$50-100 |
| Google Cloud Storage | ~$50-110 |
| MinIO (self-hosted) | ~$5-20 (server only) |

Self-hosting can cost 70-90% less than these services.

4. Performance. The README describes it as about 10x faster than NFS or SMB shares, able to handle thousands of requests per second, with erasure coding instead of RAID, and support for NVMe and SSD.
5. Features included for free: versioning, lifecycle management, server-side encryption (AES-256), bucket-level isolation, distributed mode, and event notifications (webhook, Kafka, NATS).
6. Runs in Docker, Kubernetes or on bare metal, and scales by adding nodes.
7. No egress fees when self-hosted, so download traffic does not add a separate charge.

### Scenario comparison

| Scenario | Traditional file system | Azure Blob | AWS S3 | MinIO |
|----------|-------------------------|------------|--------|-------|
| Store 10 TB of user photos | ❌ Slow, no redundancy | ⚠️ $200+/mo | ⚠️ $230+/mo | ✅ $50-80/mo |
| Serve 1M requests/day | ❌ Bottleneck | ⚠️ Egress fees | ⚠️ Egress fees | ✅ No egress fee (self-hosted) |
| Multi-region replication | ❌ Manual setup | ✅ Yes | ✅ Yes | ✅ Yes |
| No vendor lock-in | ✅ Yes | ❌ Azure only | ❌ AWS only | ✅ Yes |
| Self-hosted | ✅ Yes | ❌ Cloud only | ❌ Cloud only | ✅ Yes |
| Full data control | ✅ Yes | ❌ Limited | ❌ Limited | ✅ Yes |

### When to choose MinIO

✅ MinIO fits when you want lower-cost scalable object storage, S3 compatibility without AWS, a self-hosted or hybrid deployment, control needed for compliance such as GDPR or HIPAA, predictable costs, or high throughput for media, backups or AI/ML workloads.

⚠️ AWS S3 or Azure Blob fits better when you already depend on those clouds, do not want to run infrastructure, or need a global CDN such as CloudFront.

### What this library adds

Chd.Min.IO wraps the S3 API, resizes, compresses and converts images, returns errors in a result object, and works with both self-hosted MinIO and cloud S3-compatible services.

## Features

- `AddMinIO()` registers `IMinioClientFactory`. `UseMinIO()` configures the static client used by `FileUtils` and `ImageUtils`.
- `IMinioClientFactory` can be mocked in tests.
- Async upload and download, for one file or a batch.
- Image format detection and conversion between JPEG, PNG and WebP.
- Resize, crop, compression and a size limit.
- Transparency is kept. A file that is not a readable image fails when it is decoded.
- Buckets are created on first use. A bucket can be chosen per call, for example per tenant.
- `Update` and `Delete` keep the previous object.
- Files can be stored in MinIO/S3 or on a local or network file server (SMB/NFS).

## Registration

Use `AddMinIO()` when you inject `IMinioClientFactory`. Use `UseMinIO()` for `FileUtils` and `ImageUtils`. `AddMinIO()` does not configure those static classes.

### Dependency injection

Use this registration when your services receive `IMinioClientFactory` through dependency injection. Pass a third argument to `AddMinIO` if the settings are in a section other than `Minio`.

```csharp
var builder = WebApplication.CreateBuilder(args);

// Registers IMinioClientFactory. Reads the "Minio" section of appsettings.json.
builder.Services.AddMinIO(builder.Configuration);

var app = builder.Build();
app.Run();
```

`AddMinIO()` registers `IMinioClientFactory` as a singleton and binds `MinIOConfig` from configuration.

### Static client

Call `UseMinIO()` after building the application to configure `FileUtils` and `ImageUtils`. This overload reads the `Minio` section from the configuration files in the current working directory and throws `InvalidOperationException` if `Host` is missing.

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseMinIO();  // Reads the Minio section of appsettings.json

app.Run();
```

## Configuration

Put this section in `appsettings.json` to configure the default connection and bucket. Both `AddMinIO` (by default) and `app.UseMinIO()` read these settings.

```json
{
  "Minio": {
    "Host": "localhost:9000",
    "AccessKey": "admin",
    "SecretKey": "secret_key_for_min.io",
    "BucketName": "software",
    "Url": "http://localhost:9000",
    "UseSsl": false,
    "SkipCertificateValidation": false
  }
}
```

- `Host`: MinIO or S3 endpoint, for example `s3.amazonaws.com`. Use the host, or `host:port`, without `http://` or `https://`. `UseSsl` selects the scheme.
- `AccessKey`: access key.
- `SecretKey`: secret key.
- `BucketName`: default bucket, created if it does not exist.
- `Url`: base URL for public links. Optional.
- `UseSsl`: `true` connects over HTTPS. Default `false`. Needed when TLS ends in front of MinIO, for example at a reverse proxy or a public HTTPS domain.
- `SkipCertificateValidation`: `true` skips server certificate validation. Only for diagnostics or an internal CA. Default `false`. Do not leave it on in production.

## HTTPS and TLS

### UseSsl

The MinIO .NET SDK uses HTTP unless `UseSsl` is set. Set it when the endpoint is behind a TLS proxy such as nginx, IIS ARR, Cloudflare or a gateway, or when the server accepts HTTPS only.

```json
{
  "Minio": {
    "Host": "storage.example.com",
    "UseSsl": true
  }
}
```

Without `UseSsl: true`, an HTTPS endpoint fails with:

> MinIO API responded with message=Connection error: The SSL connection could not be established, see inner exception. Status code=0

### Internal or self-signed certificates

The same error appears when an internal CA is not trusted on the machine.

1. Preferred: install the issuing CA in the machine's Trusted Root Certification Authorities store and leave `SkipCertificateValidation` as `false`.
2. Diagnostics only: set `SkipCertificateValidation: true` while checking connectivity.

```json
{
  "Minio": {
    "Host": "internal-storage.corp.local",
    "UseSsl": true,
    "SkipCertificateValidation": true
  }
}
```

⚠️ `SkipCertificateValidation: true` turns off protection against man-in-the-middle attacks. Use it to isolate the problem, then turn it off and trust the CA.

### TLS version

The library does not pin TLS 1.2. The OS negotiates the version, including TLS 1.3 where available. This avoids handshake failures against endpoints that disable TLS 1.2.

### Code-first configuration

Pass a `MinIOConfig` object when the connection settings come from somewhere other than `appsettings.json`. The static `UseMinIO` call below replaces the configuration used by `FileUtils` and `ImageUtils` and does not read the configuration file.

```csharp
MinIODependenyInjectionExtensions.UseMinIO(null, new MinIOConfig
{
    Host = "storage.example.com",
    AccessKey = "...",
    SecretKey = "...",
    BucketName = "app",
    UseSsl = true,
    SkipCertificateValidation = false
});
```

## Dependency Injection

### Inject IMinioClientFactory

Inject the factory when you need the MinIO client itself.

```csharp
using Chd.Min.IO.Services;

public class DocumentService
{
    private readonly IMinioClientFactory _minioFactory;

    public DocumentService(IMinioClientFactory minioFactory)
    {
        _minioFactory = minioFactory;
    }

    public async Task<string> UploadDocument(Stream fileStream, string fileName)
    {
        var client = _minioFactory.GetClient();
        // Use Minio.IMinioClient for custom operations
        await client.PutObjectAsync(/*...*/);
        return "uploaded-url";
    }
}
```

### Static utils

`FileUtils` and `ImageUtils` are static. They use the client configured by `UseMinIO()`.

```csharp
using Chd.Min.IO.Utils;

[ApiController]
public class FilesController : ControllerBase
{
    [HttpPost("upload")]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        // Static methods use the client configured by UseMinIO()
        var result = await FileUtils.Upload(file);
        return Ok(new { path = result.Path });
    }
}
```

## File Operations

See [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials) for DI and testing tutorials.

### Upload one file

Use the first call for the default bucket and the file's own name. Pass `bucketName`, `objectName` or `contentType` when those should differ.

```csharp
using Chd.Min.IO.Utils;

// Default bucket
var result = await FileUtils.Upload(formFile);

// Specific bucket and path
result = await FileUtils.Upload(
    file: formFile,
    bucketName: "my-bucket",
    objectName: "documents/report.pdf");

// Custom content type
result = await FileUtils.Upload(
    file: formFile,
    objectName: "files/data.json",
    contentType: "application/json");

if (result.IsFaulted)
    Console.WriteLine($"Error: {result.ErrorMessage}");
else
    Console.WriteLine($"Uploaded to: {result.Path}");
```

### Upload several files

Uploads the files one at a time into the `documents` folder and adds `user-123-` to the beginning of each file name. Each file gets its own result, so a MinIO error on one file does not stop the remaining uploads.

```csharp
List<IFormFile> files = GetFilesFromRequest();
var results = await FileUtils.Upload(
    files: files,
    prefix: "user-123",
    bucketName: "uploads",
    path: "documents");

foreach (var result in results)
{
    if (result.IsFaulted)
        Console.WriteLine($"Error: {result.ErrorMessage}");
    else
        Console.WriteLine($"Uploaded: {result.Path}");
}
```

### Download

Reads a file from the default bucket, or from a specified bucket with the two-argument overload, and returns its contents as a `MemoryStream`. This example downloads `documents/report.pdf` and sends it to the browser as an attachment. `ContentType` is determined from the extension of the object name; an unknown extension gives `application/octet-stream`.

```csharp
var fileResult = await FileUtils.Get("documents/report.pdf");
if (!fileResult.IsFaulted)
{
    byte[] fileData = fileResult.Data.ToArray();
    string contentType = fileResult.ContentType;
    return File(fileData, contentType, "report.pdf");
}

// Specific bucket
fileResult = await FileUtils.Get(
    bucketName: "my-bucket",
    objectName: "images/photo.jpg");
```

### Update

`Update` copies the previous object to `updated/{timestamp}_{filename}` in the same folder, then stores the new file at the original path.

```csharp
var result = await FileUtils.Update(
    file: newFile,
    bucketName: "my-bucket",
    oldobjectName: "documents/report.pdf");

// Previous object: documents/updated/20241215103045_report.pdf
```

### Delete

`Delete` copies the object to `deleted/{timestamp}_{filename}` in the same folder and removes the original. `Remove` deletes the object and keeps no copy.

```csharp
var result = await FileUtils.Delete("documents/report.pdf");

result = await FileUtils.Delete(
    bucketName: "my-bucket",
    fileFullPath: "documents/report.pdf");

// Previous object: documents/deleted/20241215103045_report.pdf
```

### Network file server

Saves the file as it is to a Windows share or a mounted NFS directory instead of MinIO. The prefix is added to the start of the file name. The destination directory must already exist, and a file with the same name is overwritten.

```csharp
// Windows share
var result = await FileUtils.UploadToFileServer(
    file: formFile,
    fileServerPath: @"\\server\share\uploads",
    prefix: "user-456");

// Linux NFS path
result = await FileUtils.UploadToFileServer(
    file: formFile,
    fileServerPath: "/mnt/nfs/uploads",
    prefix: "backup");

Console.WriteLine($"Saved to: {result.Path}");
```

## Image Operations

### Upload and optimize

Resizes and compresses an image before storing it in the `products` folder. `maxkb` is the target size in kilobytes; larger images are scaled down repeatedly before the final resize to the given width and height. If the file cannot be decoded as an image, this method throws instead of returning a faulted result.

```csharp
using Chd.Min.IO.Utils;

// maxkb is in kilobytes. Transparent PNGs stay PNG.
var result = await ImageUtils.SimpleUpload(
    file: imageFile,
    bucketName: "images",
    folderName: "products",
    maxkb: 500,
    width: 1200,
    height: 800);
```

A PNG without transparency is converted to JPEG. A PNG with transparency stays PNG.

### Convert format

Pass `format` to force JPEG or WebP. `MagickFormat.A` keeps automatic selection: a PNG with alpha stays PNG, a PNG without alpha becomes JPEG.

```csharp
using ImageMagick;

var result = await ImageUtils.SimpleUpload(
    file: imageFile,
    fileName: "product-001.jpg",
    format: MagickFormat.Jpg,
    maxkb: 300,
    density: 96);

result = await ImageUtils.SimpleUpload(
    file: imageFile,
    format: MagickFormat.WebP,
    percentage: 85);

result = await ImageUtils.SimpleUpload(
    file: imageFile,
    format: MagickFormat.A);
```

### Upload several images

Converts each image to JPEG and stores it in the `products` folder of `catalog-images`. The images are processed sequentially with the same size and compression settings. `SimpleUpload` adds the folder name once.

```csharp
List<IFormFile> productImages = GetProductImages();

var results = new List<Chd.Min.IO.Containers.Result>();

foreach (var image in productImages)
{
    results.Add(await ImageUtils.SimpleUpload(
        file: image,
        bucketName: "catalog-images",
        folderName: "products",
        fileName: "product-batch-2024-" + image.FileName,
        format: MagickFormat.Jpg,
        maxkb: 512,
        width: 1024,
        height: 768));
}

foreach (var result in results)
{
    Console.WriteLine($"{result.FileName} → {result.Path}");
}
```

### Resize on download

`ImageUtils.Get` resizes only when both `width` and `height` are set, or when `aspectRatio` supplies the missing side. `ignoreAspectRatio: true` forces the exact size. `percentage` scales the image.

```csharp
var image = await ImageUtils.Get("products/chair.jpg");

// Fit inside 300x300, keep aspect ratio
var thumbnail = await ImageUtils.Get(
    objectName: "products/chair.jpg",
    width: 300,
    height: 300,
    ignoreAspectRatio: false);

// Force 500x500
var square = await ImageUtils.Get(
    objectName: "products/chair.jpg",
    width: 500,
    height: 500,
    ignoreAspectRatio: true);

// 16:9 at width 1920 gives 1920x1080
var videoThumb = await ImageUtils.Get(
    objectName: "videos/thumbnail.jpg",
    aspectRatio: "16/9",
    width: 1920);

// Half the original size
var smallImage = await ImageUtils.Get(
    objectName: "products/chair.jpg",
    percentage: 50);
```

### Image on a file server

Processes an image and saves it as JPEG on a file share. If a file with the same name already exists, this method appends a GUID to the new file name instead of overwriting the existing file; use `result.Path` to get the saved path.

```csharp
var result = await ImageUtils.UploadImageToFileServer(
    file: imageFile,
    fileServerPath: @"\\server\images\products",
    prefix: "prod",
    maxkb: 800,
    width: 1600,
    height: 1200,
    format: MagickFormat.Jpg);

Console.WriteLine($"Saved locally: {result.Path}");
```

## Result Objects

Upload, update and delete return `Result`:

```csharp
public class Result
{
    public string FileName { get; set; }
    public string Path { get; set; }
    public string ContentType { get; set; }
    public string Message { get; set; }
    public bool IsFaulted { get; set; }
    public string ErrorMessage { get; set; }
}

var result = await FileUtils.Upload(file);
if (result.IsFaulted)
{
    Log.Error($"Upload failed: {result.ErrorMessage}");
    return BadRequest(result.Message);
}
else
{
    Log.Info($"File saved to: {result.Path}");
    return Ok(new { path = result.Path, fileName = result.FileName });
}
```

Downloads return `RequestResult`:

```csharp
public class RequestResult
{
    public MemoryStream Data { get; set; }
    public string ContentType { get; set; }
    public bool IsFaulted { get; set; }
    public string ErrorMessage { get; set; }
}

var result = await FileUtils.Get("documents/file.pdf");
if (!result.IsFaulted)
{
    return File(result.Data, result.ContentType, "download.pdf");
}
```

## Image Processing Scenarios

### Avatar

Use this when the image must be an exact square.

```csharp
var result = await ImageUtils.SimpleUpload(
    file: avatarFile,
    bucketName: "user-avatars",
    fileName: $"{userId}-avatar.jpg",
    format: MagickFormat.Jpg,
    width: 512,
    height: 512,
    ignoreAspectRetio: true,
    maxkb: 200,
    density: 96);
```

### Product image with transparency

Use `MagickFormat.A` when transparent PNGs should stay PNG and other images can become JPEG.

```csharp
var result = await ImageUtils.SimpleUpload(
    file: productImage,
    bucketName: "products",
    folderName: "catalog",
    format: MagickFormat.A,
    maxkb: 800,
    width: 1200);
```

### Several sizes

Store separate sizes when each size is a file of its own. Otherwise resize on download with `ImageUtils.Get`.

```csharp
var originalPath = "products/chair-original.jpg";

var original = await ImageUtils.SimpleUpload(
    file: imageFile,
    folderName: "originals",
    fileName: originalPath,
    maxkb: 2048);

var thumbFile = imageFile;
var thumb = await ImageUtils.SimpleUpload(
    thumbFile,
    folderName: "thumbnails",
    fileName: "chair-thumb.jpg",
    width: 150,
    height: 150,
    ignoreAspectRetio: true);

var medium = await ImageUtils.SimpleUpload(
    thumbFile,
    folderName: "medium",
    fileName: "chair-medium.jpg",
    width: 600,
    height: 400);

var thumbOnDemand = await ImageUtils.Get(
    originalPath,
    width: 150,
    height: 150);
```

### Print

Use a high `density` and `percentage: 100` when the image should not be scaled for the web.

```csharp
var result = await ImageUtils.SimpleUpload(
    file: printImage,
    bucketName: "print-ready",
    density: 300,
    depth: 16,
    percentage: 100,
    format: MagickFormat.Tiff);
```

## Bucket Management

Buckets are created on first use. Pass `bucketName` to choose a bucket per environment or tenant. This works with MinIO and other S3-compatible providers.

```csharp
await FileUtils.Upload(
    file: file,
    bucketName: $"tenant-{tenantId}",
    objectName: "documents/file.pdf");

var bucketName = env.IsDevelopment()
    ? "dev-uploads"
    : "prod-uploads";

await FileUtils.Upload(file, bucketName: bucketName);
```

## Error Handling

Check `IsFaulted` for errors reported by the library. Catch exceptions for failures that are thrown, such as a network error or an image that cannot be decoded by `ImageUtils.SimpleUpload`.

```csharp
try
{
    var result = await FileUtils.Upload(file);

    if (result.IsFaulted)
    {
        _logger.LogWarning($"Upload warning: {result.Message}");
        return BadRequest(new { error = result.ErrorMessage });
    }

    return Ok(new {
        path = result.Path,
        fileName = result.FileName,
        contentType = result.ContentType
    });
}
catch (Exception ex)
{
    _logger.LogError(ex, "Upload failed");
    return StatusCode(500, "Internal server error");
}
```

- An image that Magick.NET cannot decode throws from `ImageUtils.SimpleUpload`. `UploadImageToFileServer` catches that error and returns it in the result.
- Images over `maxkb` are scaled down and then saved.
- Illegal filename characters are removed. Spaces become hyphens, and Turkish letters are replaced with ASCII letters.
- `Update` and `Delete` keep the previous object.
- Transparent PNGs stay PNG when the format is automatic.

## Image Processing Pipeline

### Format

- A PNG with an alpha channel stays PNG when the format is automatic.
- A PNG without an alpha channel is converted to JPEG.
- WebP can be requested with `format`.
- GIF stays GIF unless another format is requested.
- The format comes from the decoded image, not only from the file extension.

| Input | Transparency | Automatic output |
|-------|--------------|------------------|
| PNG | Yes | PNG |
| PNG | No | JPEG |
| JPEG | | JPEG |
| GIF | | GIF |
| WebP | | WebP |

Override the format with a value such as `format: MagickFormat.Jpg`, or pass `format: MagickFormat.A` for automatic selection.

### Size

- On upload, `width` and `height` limit the stored image. In `SimpleUpload` and `UploadImageToFileServer`, passing only one of them scales the other side to keep the aspect ratio.
- `maxkb` is in kilobytes. JPEG, GIF and BMP uploads use 2048 KB when `maxkb` is not set or is 0.
- If the image cannot be reduced below `maxkb`, it is saved at the smallest size reached.

### Validation

Magick.NET decodes the file. A file that is not an image, including a PDF renamed to `.jpg`, fails during decoding. `SimpleUpload` does not catch that exception.

### Batch

Each image in a batch is processed on its own.

### Examples

| Case | What happens |
|------|--------------|
| Phone photo of 7 MB | Resized to `width`/`height` and reduced toward `maxkb`, saved as JPEG |
| Transparent PNG logo | Saved as PNG, transparency kept |
| PDF renamed to .jpg | Decoding fails |
| Animated GIF | Saved as GIF, animation kept |

### Cache

Downloaded images from `ImageUtils.Get` are cached for 20 seconds, separately for each combination of resize parameters. The cache is a `ConcurrentDictionary`. Uploading, updating or deleting an object clears its cached images.

## Tutorials

### Product upload

This Razor Pages handler stores a product image as JPEG in a folder for the current UTC year and month, using a GUID as the file name. After a successful upload it saves the returned object path with the product. If the upload returns an error, the page is shown again with that error.

```csharp
public class CreateModel : PageModel
{
    [BindProperty]
    public IFormFile ProductImage { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (ProductImage == null)
            return Page();

        var result = await ImageUtils.SimpleUpload(
            file: ProductImage,
            bucketName: "product-images",
            folderName: $"products/{DateTime.UtcNow:yyyy/MM}",
            fileName: $"{Guid.NewGuid()}.jpg",
            format: MagickFormat.Jpg,
            maxkb: 800,
            width: 1200,
            height: 900);

        if (result.IsFaulted)
        {
            ModelState.AddModelError("", result.ErrorMessage);
            return Page();
        }

        var product = new Product
        {
            Name = ProductName,
            ImagePath = result.Path
        };
        await _db.Products.AddAsync(product);
        await _db.SaveChangesAsync();

        return RedirectToPage("./Index");
    }
}
```

### Avatar upload

The first endpoint moves the user's previous avatar to `deleted/` and stores the new one as a 512×512 JPEG. `ignoreAspectRetio: true` forces those exact dimensions, which can distort the image. The second endpoint returns the stored avatar, resized if the request includes a `size` query parameter.

```csharp
[HttpPost("avatar")]
public async Task<IActionResult> UploadAvatar(IFormFile avatar)
{
    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

    var user = await _db.Users.FindAsync(userId);
    if (!string.IsNullOrEmpty(user.AvatarPath))
    {
        await FileUtils.Delete(bucketName: "user-avatars", fileFullPath: user.AvatarPath);
    }

    var result = await ImageUtils.SimpleUpload(
        file: avatar,
        bucketName: "user-avatars",
        fileName: $"{userId}.jpg",
        format: MagickFormat.Jpg,
        width: 512,
        height: 512,
        ignoreAspectRetio: true,
        maxkb: 200);

    if (result.IsFaulted)
        return BadRequest(result.ErrorMessage);

    user.AvatarPath = result.Path;
    await _db.SaveChangesAsync();

    return Ok(new { avatarUrl = $"/api/users/{userId}/avatar" });
}

[HttpGet("{userId}/avatar")]
public async Task<IActionResult> GetAvatar(string userId, [FromQuery] int? size)
{
    var user = await _db.Users.FindAsync(userId);
    if (user == null || string.IsNullOrEmpty(user.AvatarPath))
        return NotFound();

    var result = size.HasValue
        ? await ImageUtils.Get(bucketName: "user-avatars", objectName: user.AvatarPath, width: (uint)size.Value, height: (uint)size.Value)
        : await ImageUtils.Get(bucketName: "user-avatars", objectName: user.AvatarPath);

    if (result.IsFaulted)
        return NotFound();

    return File(result.Data, result.ContentType);
}
```

### Documents with versioning

Stores each document under its category and upload date with a unique prefix. All four methods use the `company-documents` bucket. Updating or deleting a document keeps a timestamped copy of the previous object in `updated/` or `deleted/`. This is a convention implemented by the library and does not use MinIO bucket versioning.

```csharp
public class DocumentService
{
    public async Task<Result> UploadDocument(IFormFile file, string category)
    {
        var fileName = $"{category}/{DateTime.UtcNow:yyyy/MM/dd}/{Guid.NewGuid()}_{file.FileName}";

        return await FileUtils.Upload(
            file: file,
            bucketName: "company-documents",
            objectName: fileName);
    }

    public async Task<Result> UpdateDocument(IFormFile newFile, string existingPath)
    {
        // The previous object is kept under updated/ in the same folder.
        return await FileUtils.Update(
            file: newFile,
            bucketName: "company-documents",
            oldobjectName: existingPath);
    }

    public async Task<Result> DeleteDocument(string path)
    {
        // The object is copied to deleted/ in the same folder, then removed.
        return await FileUtils.Delete(bucketName: "company-documents", fileFullPath: path);
    }

    public async Task<RequestResult> DownloadDocument(string path)
    {
        return await FileUtils.Get(bucketName: "company-documents", objectName: path);
    }
}
```

### One bucket per tenant

Keeps each tenant's files in a separate bucket, which is created on that tenant's first upload. Use tenant IDs that form valid S3 bucket names, such as lowercase letters and digits. The application must still check that the caller is allowed to access the requested tenant.

```csharp
public class TenantStorageService
{
    private string GetTenantBucket(string tenantId)
    {
        return $"tenant-{tenantId}-files";
    }

    public async Task<Result> UploadTenantFile(string tenantId, IFormFile file, string folder)
    {
        var bucketName = GetTenantBucket(tenantId);
        var objectName = $"{folder}/{Guid.NewGuid()}_{file.FileName}";

        return await FileUtils.Upload(
            file: file,
            bucketName: bucketName,
            objectName: objectName);
    }

    public async Task<RequestResult> GetTenantFile(string tenantId, string path)
    {
        var bucketName = GetTenantBucket(tenantId);
        return await FileUtils.Get(bucketName, path);
    }
}
```

## Testing

Call `UseMinIO` before the tests use `FileUtils` or `ImageUtils`.

```csharp
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Chd.Min.IO.Utils;
using Chd.Min.IO.Containers;
using Microsoft.AspNetCore.Http;

[TestClass]
public class MinIOTests
{
    static MinIOTests()
    {
        var config = new MinIOConfig
        {
            Host = "localhost:9000",
            AccessKey = "minioadmin",
            SecretKey = "minioadmin",
            BucketName = "test-bucket"
        };
        MinIODependenyInjectionExtensions.UseMinIO(null, config);
    }

    [TestMethod]
    public async Task TestFileUpload()
    {
        using var fs = File.OpenRead("testfiles/sample.pdf");
        var formFile = new FormFile(fs, 0, fs.Length, "sample", "sample.pdf");

        var result = await FileUtils.Upload(formFile);

        Assert.IsFalse(result.IsFaulted);
        Assert.IsNotNull(result.Path);
        Console.WriteLine($"Uploaded to: {result.Path}");
    }

    [TestMethod]
    public async Task TestImageUploadWithOptimization()
    {
        using var fs = File.OpenRead("testfiles/photo.jpg");
        var formFile = new FormFile(fs, 0, fs.Length, "photo", "photo.jpg");

        var result = await ImageUtils.SimpleUpload(
            formFile,
            maxkb: 500,
            width: 1200,
            height: 800);

        Assert.IsFalse(result.IsFaulted);
        Assert.IsTrue(result.Path.EndsWith(".jpg"));
    }

    [TestMethod]
    public async Task TestImageDownloadWithResize()
    {
        var result = await ImageUtils.Get(
            "products/chair.jpg",
            width: 300,
            height: 300);

        Assert.IsFalse(result.IsFaulted);
        Assert.IsNotNull(result.Data);
        Assert.IsTrue(result.Data.Length < 100 * 1024);
    }
}
```

## Best Practices

- Set `maxkb`, `width` or `height` for user image uploads.
- Check `IsFaulted` before using a result.
- Use paths that group files by date, category or user.
- Use `MagickFormat.A` when transparent PNGs should stay PNG.
- `Update` and `Delete` keep previous versions. Remove old copies when they are no longer needed.
- `ImageUtils.Get` caches for 20 seconds.
- A bucket per tenant keeps tenant files apart.
- Do not hardcode bucket names when they differ by environment.
- The library does not create presigned URLs. If a file must not be public, serve it through your API.

Image optimization can reduce stored image size. The comparison above puts self-hosted MinIO at about 70-90% below the listed cloud prices, with no egress fee.

## FAQ

**Can I use Amazon S3, Wasabi or another S3-compatible provider?**
Yes. Set `Host`, `AccessKey` and `SecretKey`.

**Does it keep animated GIFs?**
Yes, unless you convert to another format.

**What happens if a 12 MB photo is uploaded with `maxkb: 2048`?**
`maxkb` is in kilobytes, so 2048 is 2 MB. The image is scaled down until it is under 2 MB. If it cannot be reduced below that size, it is saved at the smallest size reached.

**Can files be uploaded in parallel?**
Yes. The upload methods are async and can be called in parallel. The image cache is thread-safe. Call `UseMinIO()` at startup before parallel calls to `FileUtils` or `ImageUtils`.

**How does versioning work?**
`Update` copies the previous object to `updated/{timestamp}_{filename}` in the same folder. `Delete` copies it to `deleted/{timestamp}_{filename}` in the same folder and removes the original.

**Is there a file size limit?**
MinIO supports objects up to 5 TB. The library does not set a hard limit for files. `maxkb` applies to images.

**Can I store files on a file server instead of MinIO?**
Yes. Use `FileUtils.UploadToFileServer()` and `ImageUtils.UploadImageToFileServer()` for SMB or NFS paths.

**Does it work with .NET 8 and .NET 10?**
Yes. The package targets .NET 8 and .NET 10.

**How does resizing on download work?**
Call `ImageUtils.Get()` with `width` and `height`, or with `aspectRatio`. The image is resized before it is returned. Passing only `width` or only `height` does not resize it unless `aspectRatio` is also set.

**How long is the image cache?**
20 seconds. Each combination of resize parameters is cached separately. Uploading, updating or deleting the object through `FileUtils` or `ImageUtils` clears its cached versions. The cache is automatic and thread-safe.

**How do I force an aspect ratio?**
Pass `aspectRatio: "16/9"` to `ImageUtils.Get()`. With `width: 1920`, the result is 1920x1080.

**What is the difference between Result and RequestResult?**
`Result` is returned by upload, update and delete, and has `FileName` and `Path`. `RequestResult` is returned by downloads and has a `Data` stream. Both have `IsFaulted` and `ErrorMessage`.

**Are filenames sanitized?**
Yes. Invalid filename characters are removed. Spaces become hyphens.

**How many MIME types are supported?**
The content type is looked up from the file extension. The table has more than 500 extensions. Unknown extensions use `application/octet-stream`.

## Changelog

### 10.1.0

- `MinioClientFactory` and `MinIOCommon` reuse pooled `HttpClient` instances instead of creating a new `HttpClient` per call.
- `FileUtils.Update` and `FileUtils.Delete` await reads, dispose returned `MemoryStream` instances, and no longer delete the same object twice.

### Unreleased

HTTPS / TLS configuration.

- Added `MinIOConfig.UseSsl` (default `false`). When `true`, the client connects over HTTPS. This fixes `"The SSL connection could not be established"` against TLS-terminated endpoints.
- Added `MinIOConfig.SkipCertificateValidation` (default `false`) for internal or self-signed certificates and for diagnostics. Do not enable it in production.
- Both flags are used by `UseMinIO()` and by `AddMinIO()` (`IMinioClientFactory`).
- Removed the hard-coded `SslProtocols.Tls12` setting. The OS negotiates the TLS version, including TLS 1.3 where available.
- No breaking changes. The defaults keep HTTP and certificate validation.
- For HTTPS, set `"UseSsl": true`. Do not prefix `Host` with `http://` or `https://`.
- If an internal CA is not trusted, install the CA root, or set `SkipCertificateValidation = true` only while diagnosing.

### 8.5.9

Security update.

- Updated `Magick.NET-Q8-AnyCPU` from 14.2.0 to 14.10.3. The release notes list 8+ high, 20+ moderate and 12+ low severity fixes, including GHSA-6hjr-v6g4-3fm8, GHSA-72hf-fj62-w6j4 and GHSA-543g-8grm-9cw6.
- Updated `Magick.NET.Core` from 14.2.0 to 14.10.3.
- README security notes and image pipeline documentation were expanded.
- No breaking changes.

```bash
dotnet add package Chd.Min.IO --version 8.5.9
```

### 8.5.8

- Image processing features.
- MinIO integration improvements.

## Acknowledgements

- Built with the [Minio SDK](https://github.com/minio/minio-dotnet) and [Magick.NET](https://github.com/dlemstra/Magick.NET).
- Thanks to users who tested the library and sent feedback.
