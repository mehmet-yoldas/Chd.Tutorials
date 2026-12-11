using Prometheus;

namespace Chd.LoadTests;

public sealed class PrometheusServer : IDisposable
{
    private readonly KestrelMetricServer _server;
    private readonly int _port;

    public PrometheusServer(int port = 9091)
    {
        _port = port;
        _server = new KestrelMetricServer(port: port);
    }

    public void Start()
    {
        _server.Start();
        PrometheusMetrics.PublishCoordinationSeries();
        WaitUntilReady();
        Console.WriteLine($"[Prometheus] Metrics server started at http://127.0.0.1:{_port}/metrics");
    }

    public void Stop()
    {
        _server.Stop();
        Console.WriteLine("[Prometheus] Metrics server stopped");
    }

    public void Dispose() => _server.Dispose();

    private void WaitUntilReady()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        for (var i = 0; i < 20; i++)
        {
            try
            {
                var response = http.GetAsync($"http://127.0.0.1:{_port}/metrics").GetAwaiter().GetResult();
                if (response.IsSuccessStatusCode)
                    return;
            }
            catch
            {
                // still binding
            }

            Thread.Sleep(200);
        }

        Console.WriteLine($"[WARNING] http://127.0.0.1:{_port}/metrics did not answer yet. Prometheus may scrape empty until it does.");
    }
}
