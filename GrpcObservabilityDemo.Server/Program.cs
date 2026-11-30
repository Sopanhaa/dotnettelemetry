using GrpcObservabilityDemo.Server.Metrics;
using GrpcObservabilityDemo.Server.Services;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5000, endpoint =>
    {
        endpoint.Protocols = HttpProtocols.Http2;
    });

    options.ListenLocalhost(5001, endpoint =>
    {
        endpoint.Protocols = HttpProtocols.Http1;
    });
});

builder.Services.AddGrpc();
builder.Services.AddSingleton<ProductServiceMetrics>();

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("GrpcObservabilityDemo.Server"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddSource(ProductServiceImpl.ActivitySourceName)
        .AddOtlpExporter(options =>
        {
            options.Endpoint = new Uri("http://localhost:4317");
        }))
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddRuntimeInstrumentation()
        .AddMeter(ProductServiceMetrics.MeterName)
        .AddPrometheusExporter());

var app = builder.Build();

app.MapGrpcService<ProductServiceImpl>();
app.MapPrometheusScrapingEndpoint();
app.MapGet("/", () => "Communication with gRPC endpoints must be made through a gRPC client.");

app.Run();
