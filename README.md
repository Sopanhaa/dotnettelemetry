# dotnettelemetry

A .NET 10 gRPC project demonstrating application logging with `ILogger<T>` and distributed tracing with OpenTelemetry and Jaeger.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://docs.docker.com/get-docker/) with Docker Compose

## Project Structure

```text
dotnettelemetry/
├── docker-compose.yml
├── GrpcObservabilityDemo.sln
├── GrpcObservabilityDemo.Server/
│   ├── Protos/products.proto
│   ├── Services/ProductServiceImpl.cs
│   ├── Program.cs
│   └── GrpcObservabilityDemo.Server.csproj
├── GrpcObservabilityDemo.Client/
│   ├── Program.cs
│   └── GrpcObservabilityDemo.Client.csproj
└── README.md
```

## Getting Started

### 1. Restore and Build

```bash
dotnet restore
dotnet build
```

### 2. Start Jaeger

Jaeger is required to collect and display Phase 4 traces:

```bash
docker compose up -d
```

Open the Jaeger UI at [http://localhost:16686](http://localhost:16686).

### 3. Run Server

```bash
dotnet run --project GrpcObservabilityDemo.Server
```

Server address: `http://localhost:5000`

The server exports traces to the Jaeger OTLP gRPC endpoint at `http://localhost:4317`.

### 4. Run Client

Open another terminal:

```bash
dotnet run --project GrpcObservabilityDemo.Client
```

The client tests:

- List all products.
- Get product ID `1` successfully.
- Handle missing product ID `99` with `NOT_FOUND`.

Run the client again to generate additional, separate traces.

## Phase 3 – Logging

Application logging uses the built-in `ILogger<ProductServiceImpl>` and remains enabled alongside tracing.

| Log Level | Purpose |
|---|---|
| Information | Record requests and successful operations |
| Warning | Record missing product IDs |
| Error | Record unexpected exceptions |

**Key features:**

- Structured logging with named properties.
- Console logging.
- Exception details and stack traces.
- Existing gRPC responses are preserved.

## Phase 4 – Distributed Tracing

### Overview

**OpenTelemetry** is a vendor-neutral set of APIs, SDKs, and instrumentation for producing telemetry. This phase uses it only for tracing; metrics are not implemented.

A **trace** describes one request's path through operations. Each operation is represented by a **span**, which has a start time, end time, duration, attributes, and status. Parent-child relationships show how operations are connected.

**Jaeger** is the local trace backend and web UI. The OpenTelemetry SDK exports completed spans using the **OpenTelemetry Protocol (OTLP)**. Jaeger receives those spans, stores them, and makes them searchable in its UI.

In this project, an incoming gRPC call creates an ASP.NET Core server span. The custom Product Service activity becomes its child span. The current console client is not instrumented, so this phase does **not** claim client-to-server or multi-service propagation.

### Installed Packages

The server uses these stable, mutually compatible packages:

| Package | Version | Purpose |
|---|---:|---|
| `OpenTelemetry.Extensions.Hosting` | `1.21.0` | Integrates the OpenTelemetry SDK with .NET dependency injection and application hosting. It brings in the core SDK. |
| `OpenTelemetry.Exporter.OpenTelemetryProtocol` | `1.21.0` | Exports spans to Jaeger using OTLP. |
| `OpenTelemetry.Instrumentation.AspNetCore` | `1.21.0` | Automatically creates spans for incoming ASP.NET Core requests, including gRPC calls. |

A separate gRPC client instrumentation package is not installed because the server makes no outbound gRPC calls, and the console client is not being instrumented in this phase.

### OpenTelemetry Configuration

`GrpcObservabilityDemo.Server/Program.cs` contains the tracing setup:

```csharp
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("GrpcObservabilityDemo.Server"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddSource(ProductServiceImpl.ActivitySourceName)
        .AddOtlpExporter(options =>
        {
            options.Endpoint = new Uri("http://localhost:4317");
        }));
```

- `AddOpenTelemetry()` registers OpenTelemetry with the application's dependency injection container.
- `ConfigureResource(...AddService(...))` sets the service name displayed in Jaeger.
- `WithTracing(...)` configures tracing only.
- `AddAspNetCoreInstrumentation()` creates the automatic incoming gRPC server span.
- `AddSource(...)` subscribes OpenTelemetry to the custom Product Service `ActivitySource`.
- `AddOtlpExporter(...)` sends completed spans to Jaeger through OTLP gRPC on port `4317`.

The existing `AddGrpc()`, Kestrel, and `ILogger<T>` configuration remains unchanged.

Because the server runs directly on the host, it uses `localhost:4317`. Docker publishes Jaeger's container port `4317` to that host port. The hostname `jaeger` is for communication between containers on the Compose network, not for a process running on the host.

### Custom ActivitySource and Activities

`GrpcObservabilityDemo.Server/Services/ProductServiceImpl.cs` defines one named source:

```csharp
public const string ActivitySourceName =
    "GrpcObservabilityDemo.Server.ProductService";

private static readonly ActivitySource ActivitySource =
    new(ActivitySourceName);
```

An `ActivitySource` creates activities. OpenTelemetry listens to this source because its name is registered with `AddSource(...)` in `Program.cs`.

Each method starts a custom activity:

```csharp
using var activity = ActivitySource.StartActivity("ProductService.GetProduct");
activity?.SetTag("product.id", request.Id);
```

- `StartActivity(...)` starts a span and gives it a meaningful operation name.
- `using var` disposes the activity when the method exits, completing the span and recording its duration.
- `SetTag(...)` adds a structured span attribute that can be inspected in Jaeger.
- `activity?.` safely handles the nullable activity returned when no listener is enabled.

The custom spans contain:

| Operation | Attributes | Status |
|---|---|---|
| `ProductService.GetProduct` | `product.id`, `product.found` | `OK` when found; `ERROR` with `Product not found` when missing |
| `ProductService.ListProducts` | `product.count` | `OK` after the response is created |

Unexpected exceptions set the span status to `ERROR` and add the original exception to the span with `activity?.AddException(exception)`. Existing `ILogger` error logging and exception rethrowing are preserved.

### Trace Concepts

| Concept | Example in this project |
|---|---|
| **Trace ID** | A 32-character hexadecimal ID shared by every span belonging to one gRPC request. |
| **Span ID** | A 16-character hexadecimal ID that uniquely identifies one operation within a trace. |
| **Parent Span ID** | The ID of the operation that caused the current operation. The custom Product Service span references the ASP.NET Core server span as its parent. |
| **Activity** | .NET's representation of an in-progress span. It holds IDs, attributes, status, timing, and parent information. |
| **ActivitySource** | The named factory used to create activities for the Product Service. |
| **Trace Context** | Trace and parent identifiers used to connect operations. Across processes, context is normally propagated in metadata such as the W3C `traceparent` header. |
| **Span attributes** | Structured details such as `product.id=1`, `product.found=true`, or `product.count=3`. |
| **Span status** | `OK` indicates successful completion. `ERROR` identifies the not-found outcome or an unexpected failure. |
| **Span duration** | The elapsed time between starting and disposing an activity. Jaeger displays it in the trace timeline. |

For the current application, ASP.NET Core establishes the incoming server activity. `StartActivity(...)` inside the service uses that current activity as its parent, so both spans share a Trace ID and appear in one trace. Separate RPC calls create separate traces.

### Jaeger with Docker Compose

The root `docker-compose.yml` runs `jaegertracing/jaeger:2.23.0` and publishes:

| Host port | Purpose |
|---:|---|
| `16686` | Jaeger UI and query API |
| `4317` | OTLP gRPC receiver used by this application |
| `4318` | OTLP HTTP receiver, available for other local tests |

Start and inspect Jaeger:

```bash
docker compose up -d
docker compose ps
```

Stop Jaeger when finished:

```bash
docker compose down
```

If Docker reports that ports `4317`, `4318`, or `16686` are already allocated, another local service is using them. Check with `docker ps`. If an existing Jaeger instance already publishes these ports, the application can export to that instance instead.

### Test and View Traces

1. Start Jaeger and the server.
2. Run the client once. It executes all three required scenarios:

| Scenario | Expected gRPC result | Expected custom span |
|---|---|---|
| `GetProduct(1)` | Returns Keyboard | `product.id=1`, `product.found=true`, status `OK` |
| `GetProduct(99)` | Returns `NOT_FOUND` | `product.id=99`, `product.found=false`, status `ERROR`, description `Product not found` |
| `ListProducts()` | Returns all three products | `product.count=3`, status `OK` |

3. Run the client additional times to verify that repeated requests receive different Trace IDs.
4. Open [http://localhost:16686](http://localhost:16686).
5. In **Search**, select service `GrpcObservabilityDemo.Server` and choose **Find Traces**.
6. Open a trace and inspect the operation names, parent-child timeline, IDs, attributes, statuses, and durations.
7. Select `ProductService.GetProduct` or `ProductService.ListProducts` from the operation filter to focus on custom spans.

The server console continues to show Information logs for successful requests and Warning logs for product `99`.

### Example Trace

An actual successful `GetProduct(1)` test produced this parent-child structure. IDs and durations will differ on every run:

```text
Trace ID: 03c749dfed712c42b777f7bb4c9f73be

POST /products.ProductService/GetProduct
  Span ID: fd2b696143317c6c
  Duration: 3760 µs
  └── ProductService.GetProduct
      Span ID: 2ee723bee6146d9d
      Parent Span ID: fd2b696143317c6c
      Duration: 328 µs
      product.id: 1
      product.found: true
      otel.status_code: OK
```

Other verified examples included `ProductService.GetProduct` for ID `99` with `product.found=false` and status `ERROR`, and `ProductService.ListProducts` with `product.count=3` and status `OK`.

## Scope

Phases 3 and 4 provide logs and traces while preserving the original gRPC behavior. Metrics and Phase 5 are intentionally not implemented.
