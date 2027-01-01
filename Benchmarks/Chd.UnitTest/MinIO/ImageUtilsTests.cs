using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Chd.Min.IO.Containers;
using Chd.Min.IO.Utils;
using ImageMagick;
using Microsoft.AspNetCore.Http;

namespace Chd.UnitTest.MinIO;

[CollectionDefinition("MinIO", DisableParallelization = true)]
public class MinIOCollection { }

[Collection("MinIO")]
public sealed class ImageUtilsTests : IDisposable
{
    private readonly FakeStorage _storage = new();

    public ImageUtilsTests()
    {
        MinIODependenyInjectionExtensions.UseMinIO(null, new MinIOConfig
        {
            Host = $"127.0.0.1:{_storage.Port}",
            AccessKey = "minioadmin",
            SecretKey = "minioadmin",
            BucketName = "test-bucket"
        });
    }

    public void Dispose() => _storage.Dispose();

    [Theory]
    [InlineData(200u, null, null, 200u, 100u)]
    [InlineData(null, 50u, null, 100u, 50u)]
    [InlineData(300u, 300u, false, 300u, 150u)]
    [InlineData(300u, 300u, true, 300u, 300u)]
    public async Task SimpleUpload_Resizes_With_One_Or_Both_Dimensions(uint? width, uint? height, bool? ignoreAspectRatio, uint expectedWidth, uint expectedHeight)
    {
        var result = await ImageUtils.SimpleUpload(Image(400, 200, MagickFormat.Png, noise: false), folderName: "images",
            fileName: Guid.NewGuid().ToString("N") + ".png", width: width, height: height, ignoreAspectRetio: ignoreAspectRatio);

        Assert.False(result.IsFaulted, result.ErrorMessage);
        using var saved = new MagickImage(_storage.Objects[result.Path]);
        Assert.Equal(expectedWidth, saved.Width);
        Assert.Equal(expectedHeight, saved.Height);
    }

    [Fact]
    public async Task SimpleUpload_Honors_Caller_MaxKb_For_Jpeg()
    {
        IFormFile file = Image(2400, 1800, MagickFormat.Jpeg, noise: true);
        var limited = await ImageUtils.SimpleUpload(file, folderName: "images", fileName: $"{Guid.NewGuid():N}.jpg", maxkb: 60);
        Assert.False(limited.IsFaulted, limited.ErrorMessage);

        var unlimited = await ImageUtils.SimpleUpload(Image(2400, 1800, MagickFormat.Jpeg, noise: true), folderName: "images", fileName: $"{Guid.NewGuid():N}.jpg", maxkb: 10000);
        Assert.False(unlimited.IsFaulted, unlimited.ErrorMessage);

        var defaults = await ImageUtils.SimpleUpload(Image(2400, 1800, MagickFormat.Jpeg, noise: true), folderName: "images", fileName: $"{Guid.NewGuid():N}.jpg");
        Assert.False(defaults.IsFaulted, defaults.ErrorMessage);

        using var limitedImage = new MagickImage(_storage.Objects[limited.Path]);
        using var unlimitedImage = new MagickImage(_storage.Objects[unlimited.Path]);
        using var defaultImage = new MagickImage(_storage.Objects[defaults.Path]);

        Assert.True(_storage.Objects[limited.Path].Length < _storage.Objects[defaults.Path].Length / 2, $"Limited: {_storage.Objects[limited.Path].Length}, default: {_storage.Objects[defaults.Path].Length}");
        Assert.True(limitedImage.Width < 2400);
        Assert.Equal(2400u, unlimitedImage.Width);
        Assert.Equal(2400u, defaultImage.Width);
    }

    [Theory]
    [InlineData(800u, 400u, 1920u, 1920u, 1080u)]
    [InlineData(400u, 800u, 1920u, 1920u, 1080u)]
    [InlineData(800u, 400u, null, 800u, 450u)]
    [InlineData(400u, 800u, null, 1422u, 800u)]
    public async Task Get_With_AspectRatio_Uses_Given_Width(uint sourceWidth, uint sourceHeight, uint? width, uint expectedWidth, uint expectedHeight)
    {
        var upload = await ImageUtils.SimpleUpload(Image(sourceWidth, sourceHeight, MagickFormat.Png, noise: false), folderName: "images", fileName: $"{Guid.NewGuid():N}.png");
        Assert.False(upload.IsFaulted, upload.ErrorMessage);

        var result = await ImageUtils.Get(upload.Path, aspectRatio: "16/9", width: width);

        Assert.False(result.IsFaulted, result.ErrorMessage);
        using var image = new MagickImage(result.Data.ToArray());
        Assert.Equal(expectedWidth, image.Width);
        Assert.Equal(expectedHeight, image.Height);
    }

    [Theory]
    [InlineData(200u, null, null, 200u, 100u)]
    [InlineData(null, 50u, null, 100u, 50u)]
    [InlineData(300u, 300u, true, 300u, 300u)]
    public async Task UploadImageToFileServer_Resizes_With_One_Or_Both_Dimensions(uint? width, uint? height, bool? ignoreAspectRatio, uint expectedWidth, uint expectedHeight)
    {
        var directory = Path.Combine(Path.GetTempPath(), "chd-minio-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var result = await ImageUtils.UploadImageToFileServer(Image(400, 200, MagickFormat.Png, noise: false), directory,
                width: width, height: height, ignoreAspectRetio: ignoreAspectRatio);

            Assert.False(result.IsFaulted, result.Message);
            using var saved = new MagickImage(result.Path);
            Assert.Equal(expectedWidth, saved.Width);
            Assert.Equal(expectedHeight, saved.Height);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task UploadImageToFileServer_Honors_Caller_MaxKb_For_Jpeg()
    {
        var directory = Path.Combine(Path.GetTempPath(), "chd-minio-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var limited = await ImageUtils.UploadImageToFileServer(Image(2400, 1800, MagickFormat.Jpeg, noise: true), directory, fileName: "limited.jpg", maxkb: 60);
            var unlimited = await ImageUtils.UploadImageToFileServer(Image(2400, 1800, MagickFormat.Jpeg, noise: true), directory, fileName: "unlimited.jpg", maxkb: 10000);
            var defaults = await ImageUtils.UploadImageToFileServer(Image(2400, 1800, MagickFormat.Jpeg, noise: true), directory, fileName: "default.jpg");

            Assert.False(limited.IsFaulted, limited.Message);
            Assert.False(unlimited.IsFaulted, unlimited.Message);
            Assert.False(defaults.IsFaulted, defaults.Message);

            using var limitedImage = new MagickImage(limited.Path);
            using var unlimitedImage = new MagickImage(unlimited.Path);
            using var defaultImage = new MagickImage(defaults.Path);
            Assert.True(new FileInfo(limited.Path).Length < new FileInfo(defaults.Path).Length / 2);
            Assert.True(limitedImage.Width < 2400);
            Assert.Equal(2400u, unlimitedImage.Width);
            Assert.Equal(2400u, defaultImage.Width);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task Get_Caches_Each_Resize_Separately()
    {
        var upload = await ImageUtils.SimpleUpload(Image(800, 400, MagickFormat.Png, noise: false), folderName: "images",
            fileName: Guid.NewGuid().ToString("N") + ".png");
        Assert.False(upload.IsFaulted, upload.ErrorMessage);

        async Task<(uint Width, uint Height)> GetSize(string? aspectRatio = null, uint? width = null, uint? height = null, int? percentage = null)
        {
            var result = await ImageUtils.Get(upload.Path, aspectRatio: aspectRatio, ignoreAspectRatio: null,
                width: width, height: height, percentage: percentage);
            Assert.False(result.IsFaulted, result.ErrorMessage);
            using var image = new MagickImage(result.Data.ToArray());
            return (image.Width, image.Height);
        }

        Assert.Equal((100u, 50u), await GetSize(width: 100, height: 100));
        Assert.Equal((400u, 200u), await GetSize(width: 400, height: 400));
        Assert.Equal((320u, 180u), await GetSize(aspectRatio: "16/9", width: 320));
        Assert.Equal((300u, 300u), await GetSize(aspectRatio: "1/1", width: 300));
        Assert.Equal((200u, 100u), await GetSize(percentage: 25));
        Assert.Equal((800u, 400u), await GetSize());

        // Repeated requests are served from the cache.
        _storage.Objects[upload.Path] = Array.Empty<byte>();
        Assert.Equal((100u, 50u), await GetSize(width: 100, height: 100));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Upload_Clears_All_Cached_Versions_Of_Object(bool imageUpload)
    {
        var name = Guid.NewGuid().ToString("N") + ".png";
        var upload = await ImageUtils.SimpleUpload(Image(400, 200, MagickFormat.Png, noise: false), folderName: "images", fileName: name);
        var other = await ImageUtils.SimpleUpload(Image(300, 100, MagickFormat.Png, noise: false), folderName: "images",
            fileName: Guid.NewGuid().ToString("N") + ".png");
        Assert.False(upload.IsFaulted, upload.ErrorMessage);
        Assert.False(other.IsFaulted, other.ErrorMessage);

        Assert.Equal((400u, 200u), await Size(upload.Path));
        Assert.Equal((200u, 100u), await Size(upload.Path, 200, 100));
        Assert.Equal((300u, 100u), await Size(other.Path));

        var replacement = Image(100, 300, MagickFormat.Png, noise: false);
        var result = imageUpload
            ? await ImageUtils.SimpleUpload(replacement, folderName: "images", fileName: name)
            : await FileUtils.Upload(replacement, bucketName: "test-bucket", objectName: upload.Path);
        Assert.False(result.IsFaulted, result.ErrorMessage);
        Assert.Equal(upload.Path, result.Path);

        _storage.Objects[other.Path] = Array.Empty<byte>();
        Assert.Equal((100u, 300u), await Size(upload.Path));
        Assert.Equal((33u, 100u), await Size(upload.Path, 200, 100));
        Assert.Equal((300u, 100u), await Size(other.Path));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_Clears_All_Cached_Versions_Of_Object(bool permanent)
    {
        var upload = await ImageUtils.SimpleUpload(Image(400, 200, MagickFormat.Png, noise: false), folderName: "images",
            fileName: Guid.NewGuid().ToString("N") + ".png");
        Assert.False(upload.IsFaulted, upload.ErrorMessage);
        Assert.Equal((400u, 200u), await Size(upload.Path));
        Assert.Equal((200u, 100u), await Size(upload.Path, 200, 100));

        var result = permanent ? await FileUtils.Remove(upload.Path) : await FileUtils.Delete(upload.Path);
        Assert.False(result.IsFaulted, result.ErrorMessage);
        Assert.False(_storage.Objects.ContainsKey(upload.Path));

        var replacement = Image(100, 300, MagickFormat.Png, noise: false);
        using var data = new MemoryStream();
        replacement.CopyTo(data);
        _storage.Objects[upload.Path] = data.ToArray();

        Assert.Equal((100u, 300u), await Size(upload.Path));
        Assert.Equal((33u, 100u), await Size(upload.Path, 200, 100));
    }

    [Fact]
    public async Task Get_Can_Read_And_Fill_Cache_Concurrently()
    {
        var upload = await ImageUtils.SimpleUpload(Image(400, 200, MagickFormat.Png, noise: false), folderName: "images",
            fileName: Guid.NewGuid().ToString("N") + ".png");
        Assert.False(upload.IsFaulted, upload.ErrorMessage);

        var sizes = await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            Task.Run(() => i % 2 == 0 ? Size(upload.Path) : Size(upload.Path, 200, 100))));

        for (var i = 0; i < sizes.Length; i++)
            Assert.Equal(i % 2 == 0 ? (400u, 200u) : (200u, 100u), sizes[i]);
    }

    private async Task<(uint Width, uint Height)> Size(string path, uint? width = null, uint? height = null)
    {
        var result = await ImageUtils.Get(path, width: width, height: height);
        Assert.False(result.IsFaulted, result.ErrorMessage);
        using var image = new MagickImage(result.Data.ToArray());
        return (image.Width, image.Height);
    }

    private static IFormFile Image(uint width, uint height, MagickFormat format, bool noise)
    {
        using var image = new MagickImage(MagickColors.White, width, height);
        if (noise)
            image.AddNoise(NoiseType.Uniform);
        image.Format = format;
        var bytes = image.ToByteArray();
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", format == MagickFormat.Jpeg ? "image.jpg" : "image.png");
    }

    private sealed class FakeStorage : IDisposable
    {
        private readonly HttpListener _listener = new();
        public int Port { get; }
        public ConcurrentDictionary<string, byte[]> Objects { get; } = new();

        public FakeStorage()
        {
            var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            Port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            _listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
            _listener.Start();
            _ = Task.Run(Loop);
        }

        private async Task Loop()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;
                try { context = await _listener.GetContextAsync(); }
                catch { return; }

                try
                {
                    var request = context.Request;
                    var path = Uri.UnescapeDataString(request.Url!.AbsolutePath);
                    var key = path.Split('/', 3).Length == 3 ? path.Split('/', 3)[2] : "";
                    var response = context.Response;

                    if (request.HttpMethod == "PUT")
                    {
                        using var body = new MemoryStream();
                        await request.InputStream.CopyToAsync(body);
                        var bytes = body.ToArray();
                        if ((request.Headers["Content-Encoding"] ?? "").Contains("aws-chunked") ||
                            (request.Headers["x-amz-content-sha256"] ?? "").StartsWith("STREAMING-"))
                            bytes = DecodeChunked(bytes);
                        if (key.Length > 0)
                            Objects[key] = bytes;
                        response.Headers["ETag"] = "\"d41d8cd98f00b204e9800998ecf8427e\"";
                    }
                    else if (request.HttpMethod == "DELETE" && key.Length > 0)
                    {
                        Objects.TryRemove(key, out _);
                        response.StatusCode = 204;
                    }
                    else if (request.HttpMethod == "GET" && key.Length > 0)
                    {
                        if (Objects.TryGetValue(key, out var data))
                        {
                            response.ContentLength64 = data.Length;
                            await response.OutputStream.WriteAsync(data);
                        }
                        else
                            response.StatusCode = 404;
                    }
                    else if (request.HttpMethod == "GET" && request.Url.Query.Contains("location"))
                    {
                        var data = Encoding.UTF8.GetBytes("<LocationConstraint xmlns=\"http://s3.amazonaws.com/doc/2006-03-01/\">us-east-1</LocationConstraint>");
                        response.ContentType = "application/xml";
                        response.ContentLength64 = data.Length;
                        await response.OutputStream.WriteAsync(data);
                    }
                    response.Close();
                }
                catch
                {
                    try { context.Response.Abort(); } catch { }
                }
            }
        }

        private static byte[] DecodeChunked(byte[] input)
        {
            using var output = new MemoryStream();
            var position = 0;
            while (position < input.Length)
            {
                var end = position;
                while (end + 1 < input.Length && !(input[end] == 13 && input[end + 1] == 10))
                    end++;
                var header = Encoding.ASCII.GetString(input, position, end - position);
                var size = Convert.ToInt32(header.Split(';')[0], 16);
                if (size == 0)
                    break;
                position = end + 2;
                output.Write(input, position, size);
                position += size + 2;
            }
            return output.ToArray();
        }

        public void Dispose() => _listener.Close();
    }
}
