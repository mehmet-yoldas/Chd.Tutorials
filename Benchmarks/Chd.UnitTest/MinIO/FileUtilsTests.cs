using System.Net;
using System.Text;
using Chd.Min.IO.Containers;
using Chd.Min.IO.Utils;

namespace Chd.UnitTest.MinIO;

[Collection("MinIO")]
public sealed class FileUtilsTests
{
    [Theory]
    [InlineData("documents/report.pdf", "application/pdf", false)]
    [InlineData("documents/report.pdf", "application/pdf", true)]
    [InlineData("images/photo.PNG", "image/png", false)]
    [InlineData("documents/data.unknownext", "application/octet-stream", false)]
    public async Task Get_Sets_ContentType(string objectName, string expected, bool specificBucket)
    {
        var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();

        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();

        var content = Encoding.UTF8.GetBytes("test content");
        var requestedBucket = specificBucket ? "other-bucket" : "test-bucket";
        var requestedPaths = new System.Collections.Concurrent.ConcurrentQueue<string>();

        var server = Task.Run(async () =>
        {
            while (listener.IsListening)
            {
                HttpListenerContext context;
                try { context = await listener.GetContextAsync(); }
                catch { return; }

                try
                {
                    var request = context.Request;
                    var response = context.Response;
                    byte[]? data = null;

                    if (request.Url!.Query.Contains("location"))
                    {
                        data = Encoding.UTF8.GetBytes("<LocationConstraint xmlns=\"http://s3.amazonaws.com/doc/2006-03-01/\">us-east-1</LocationConstraint>");
                        response.ContentType = "application/xml";
                    }
                    else if (request.HttpMethod == "GET" && request.Url.AbsolutePath.Trim('/').Contains('/'))
                    {
                        requestedPaths.Enqueue(Uri.UnescapeDataString(request.Url.AbsolutePath));
                        data = content;
                    }

                    if (data != null)
                    {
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
        });

        try
        {
            MinIODependenyInjectionExtensions.UseMinIO(null, new MinIOConfig
            {
                Host = $"127.0.0.1:{port}",
                AccessKey = "minioadmin",
                SecretKey = "minioadmin",
                BucketName = "test-bucket"
            });

            var result = specificBucket
                ? await FileUtils.Get(requestedBucket, objectName)
                : await FileUtils.Get(objectName);

            Assert.False(result.IsFaulted, result.ErrorMessage);
            Assert.Equal(expected, result.ContentType);
            Assert.Equal(content, result.Data.ToArray());
            Assert.Contains($"/{requestedBucket}/{objectName}", requestedPaths);
        }
        finally
        {
            listener.Close();
            await server;
        }
    }
}
