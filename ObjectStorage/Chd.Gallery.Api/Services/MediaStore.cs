using Chd.Gallery.Api.Models;
using Chd.Min.IO.Consts;
using Chd.Min.IO.Containers;
using Chd.Min.IO.Utils;
using ImageMagick;
using Minio;
using Minio.DataModel;

namespace Chd.Gallery.Api.Services;

public class MediaStore
{
    static MediaStore? shared;
    private readonly IMinioClient _listClient;
    private readonly string _disk;

    public static MediaStore Open(IWebHostEnvironment environment) =>
        shared ??= new MediaStore(environment);

    MediaStore(IWebHostEnvironment environment)
    {
        _disk = Path.Combine(environment.ContentRootPath, "file-server");
        Directory.CreateDirectory(_disk);
        _listClient = new MinioClient()
            .WithEndpoint(AppSettings.Host)
            .WithCredentials(AppSettings.AccessKey, AppSettings.SecretKey)
            .Build();
    }

    public async Task<GalleryView> ViewAsync()
    {
        var found = await ListObjectsAsync();
        var items = new List<MediaItem>();
        var copies = new List<MediaItem>();
        foreach (var item in found)
        {
            if (item.IsDir)
                continue;
            var copy = item.Key.Contains("/deleted/", StringComparison.OrdinalIgnoreCase)
                || item.Key.Contains("/updated/", StringComparison.OrdinalIgnoreCase);
            var current = item.Key.StartsWith("images/", StringComparison.OrdinalIgnoreCase)
                || item.Key.StartsWith("videos/", StringComparison.OrdinalIgnoreCase)
                || item.Key.StartsWith("files/", StringComparison.OrdinalIgnoreCase);
            if (!copy && !current)
                continue;
            var media = new MediaItem(item.Key, KindOf(item.Key), "minio");
            if (copy)
                copies.Add(media);
            else
                items.Add(media);
        }

        var disk = Directory.GetFiles(_disk)
            .Select(path => new MediaItem(Path.GetFileName(path), KindOf(path), "disk"))
            .ToList();

        return new GalleryView(
            items.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            copies.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            disk.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList());
    }

    public async Task<(byte[] Bytes, string ContentType)?> ReadAsync(
        string name, uint? width, uint? height, int? percentage, string? aspect, bool? ignoreAspect)
    {
        try
        {
            var transform = width != null || height != null || percentage != null || !string.IsNullOrWhiteSpace(aspect);
            if (IsImage(name) && transform)
            {
                var image = await ImageUtils.Get(name, aspect, ignoreAspect, width, height, percentage);
                if (image.IsFaulted || image.Data == null || image.Data.Length == 0)
                    return null;
                return (image.Data.ToArray(), image.ContentType ?? ContentTypeOf(name));
            }

            var file = await FileUtils.Get(name);
            if (file.IsFaulted || file.Data == null || file.Data.Length == 0)
                return null;
            return (file.Data.ToArray(), ContentTypeOf(name));
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task<UploadOutcome> SaveAsync(UploadRequest request)
    {
        var items = new List<MediaItem>();
        var errors = new List<string>();
        var files = request.Files.Where(file => file.Length > 0).ToList();
        if (files.Count == 0)
        {
            errors.Add("Choose a file.");
            return new UploadOutcome(items, errors);
        }

        var format = FormatOf(request.Format);
        var prefix = string.IsNullOrWhiteSpace(request.Prefix) ? null : request.Prefix.Trim();

        switch (request.Destination)
        {
            case "file":
                if (files.Count == 1)
                    Add(items, errors, await Guard(() => FileUtils.Upload(files[0], ObjectName(files[0], prefix), files[0].ContentType)), "minio");
                else
                {
                    foreach (var result in await GuardMany(() => FileUtils.Upload(files, prefix, path: "files")))
                        Add(items, errors, result, "minio");
                }
                break;
            case "disk-image":
                foreach (var file in files)
                {
                    Add(items, errors, await Guard(() => ImageUtils.UploadImageToFileServer(
                        file, _disk, prefix, ignoreAspectRetio: request.IgnoreAspect, width: request.Width,
                        height: request.Height, percentage: request.Percentage, maxkb: request.MaxKb,
                        density: request.Density, depth: request.Depth, format: format)), "disk");
                }
                break;
            case "disk-file":
                foreach (var file in files)
                    Add(items, errors, await Guard(() => FileUtils.UploadToFileServer(file, _disk, prefix)), "disk");
                break;
            default:
                if (files.Count == 1)
                {
                    Add(items, errors, await Guard(() => ImageUtils.SimpleUpload(
                        files[0], folderName: "images", fileName: Prefixed(files[0].FileName, prefix), format: format,
                        ignoreAspectRetio: request.IgnoreAspect, width: request.Width, height: request.Height,
                        percentage: request.Percentage, maxkb: request.MaxKb, density: request.Density,
                        depth: request.Depth)), "minio");
                }
                else
                {
                    foreach (var result in await GuardMany(() => ImageUtils.Upload(
                        files, prefix ?? "batch", folderName: "images", format: format,
                        ignoreAspectRetio: request.IgnoreAspect, width: request.Width, height: request.Height,
                        percentage: request.Percentage, maxkb: request.MaxKb, density: request.Density,
                        depth: request.Depth)))
                        Add(items, errors, result, "minio");
                }
                break;
        }

        return new UploadOutcome(items, errors);
    }

    public async Task<string?> ReplaceAsync(string name, IFormFile file)
    {
        var result = await Guard(() => FileUtils.Update(file, name, file.ContentType));
        return result.IsFaulted ? result.ErrorMessage ?? result.Message : null;
    }

    public async Task<string?> RemoveAsync(string name, bool permanent)
    {
        var result = permanent
            ? await Guard(() => FileUtils.Remove(name))
            : await Guard(() => FileUtils.Delete(name));
        return result.IsFaulted ? result.ErrorMessage ?? result.Message : null;
    }

    public (byte[] Bytes, string ContentType)? ReadDisk(string name)
    {
        var path = DiskPath(name);
        if (path == null || !File.Exists(path))
            return null;
        return (File.ReadAllBytes(path), ContentTypeOf(path));
    }

    public bool RemoveDisk(string name)
    {
        var path = DiskPath(name);
        if (path == null || !File.Exists(path))
            return false;
        File.Delete(path);
        return true;
    }

    async Task<List<Item>> ListObjectsAsync()
    {
        var found = new List<Item>();
        var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = _listClient.ListObjectsAsync(
                new ListObjectsArgs().WithBucket(AppSettings.BucketName).WithRecursive(true))
            .Subscribe(new ItemCollector(found, done));
        try
        {
            await done.Task;
        }
        catch (Exception)
        {
            return [];
        }
        return found;
    }

    string? DiskPath(string name)
    {
        var fileName = Path.GetFileName(name);
        if (string.IsNullOrWhiteSpace(fileName))
            return null;
        var path = Path.GetFullPath(Path.Combine(_disk, fileName));
        var root = Path.GetFullPath(_disk + Path.DirectorySeparatorChar);
        return path.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? path : null;
    }

    static async Task<Result> Guard(Func<Task<Result>> call)
    {
        try
        {
            return await call();
        }
        catch (Exception ex)
        {
            return new Result { IsFaulted = true, Message = ex.Message, ErrorMessage = ex.Message };
        }
    }

    static async Task<List<Result>> GuardMany(Func<Task<List<Result>>> call)
    {
        try
        {
            return await call();
        }
        catch (Exception ex)
        {
            return [new Result { IsFaulted = true, Message = ex.Message, ErrorMessage = ex.Message }];
        }
    }

    static string ObjectName(IFormFile file, string? prefix)
    {
        var folder = file.ContentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase) ? "videos" : "files";
        return folder + "/" + Prefixed(file.FileName, prefix);
    }

    static string Prefixed(string fileName, string? prefix) =>
        string.IsNullOrWhiteSpace(prefix) ? fileName : prefix + "-" + fileName;

    static void Add(List<MediaItem> items, List<string> errors, Result result, string place)
    {
        if (result.IsFaulted)
        {
            errors.Add(result.ErrorMessage ?? result.Message);
            return;
        }
        var name = place == "disk" ? result.FileName : result.Path;
        items.Add(new MediaItem(name, KindOf(name), place));
    }

    static MagickFormat FormatOf(string? value) => value?.ToLowerInvariant() switch
    {
        "jpg" or "jpeg" => MagickFormat.Jpg,
        "png" => MagickFormat.Png,
        "webp" => MagickFormat.WebP,
        _ => MagickFormat.A
    };

    static bool IsImage(string name)
    {
        var extension = Path.GetExtension(name).ToLowerInvariant();
        return extension is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".bmp";
    }

    static string KindOf(string name)
    {
        if (IsImage(name))
            return "image";
        var extension = Path.GetExtension(name).ToLowerInvariant();
        return extension is ".mp4" or ".webm" or ".mov" or ".ogv" ? "video" : "file";
    }

    static string ContentTypeOf(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".bmp" => "image/bmp",
        ".mp4" => "video/mp4",
        ".webm" => "video/webm",
        ".mov" => "video/quicktime",
        ".ogv" => "video/ogg",
        _ => "application/octet-stream"
    };

    sealed class ItemCollector(List<Item> items, TaskCompletionSource<bool> done) : IObserver<Item>
    {
        public void OnCompleted() => done.TrySetResult(true);
        public void OnError(Exception error) => done.TrySetException(error);
        public void OnNext(Item value) => items.Add(value);
    }
}
