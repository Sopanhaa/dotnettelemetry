using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace GrpcObservabilityDemo.Server.Metrics;

public sealed class ProductServiceMetrics
{
    public const string MeterName = "GrpcObservabilityDemo.Server.ProductService";

    private static readonly Meter ProductMeter = new(MeterName);

    private readonly Counter<long> _requestsTotal;
    private readonly Counter<long> _requestResultsTotal;
    private readonly Histogram<double> _requestDuration;
    private int _activeRequests;

    public ProductServiceMetrics()
    {
        _requestsTotal = ProductMeter.CreateCounter<long>(
            "product_service.requests.total",
            unit: "{request}",
            description: "Total Product Service requests started.");

        _requestResultsTotal = ProductMeter.CreateCounter<long>(
            "product_service.request.results.total",
            unit: "{request}",
            description: "Total completed Product Service requests by outcome.");

        _requestDuration = ProductMeter.CreateHistogram<double>(
            "product_service.request.duration",
            unit: "ms",
            description: "Product Service request duration in milliseconds.");

        ProductMeter.CreateObservableGauge(
            "product_service.requests.active",
            () => Volatile.Read(ref _activeRequests),
            unit: "{request}",
            description: "Current number of active Product Service requests.");
    }

    public void RequestStarted(string rpcMethod)
    {
        _requestsTotal.Add(
            1,
            new KeyValuePair<string, object?>("rpc.method", rpcMethod));

        Interlocked.Increment(ref _activeRequests);
    }

    public void RequestCompleted(string rpcMethod, string requestStatus, double durationMilliseconds)
    {
        var tags = new TagList
        {
            { "rpc.method", rpcMethod },
            { "request.status", requestStatus }
        };

        try
        {
            _requestResultsTotal.Add(1, tags);
            _requestDuration.Record(durationMilliseconds, tags);
        }
        finally
        {
            Interlocked.Decrement(ref _activeRequests);
        }
    }
}
