# dotnettelemetry

A .NET 10 gRPC project demonstrating logging with `ILogger<T>`, distributed tracing with OpenTelemetry and Jaeger, and metrics with OpenTelemetry, Prometheus, and Grafana.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://docs.docker.com/get-docker/) with Docker Compose

## Project Structure

```text
dotnettelemetry/
├── docker-compose.yml
├── prometheus.yml
├── grafana/
│   ├── dashboards/product-service.json
│   └── provisioning/
│       ├── dashboards/dashboards.yml
│       └── datasources/prometheus.yml
├── GrpcObservabilityDemo.sln
├── GrpcObservabilityDemo.Server/
│   ├── Metrics/ProductServiceMetrics.cs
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

Run these commands from the project root.

### 1. Restore and Build

```bash
dotnet restore
dotnet build
```

### 2. Start Monitoring Services

```bash
docker compose up -d
docker compose ps
```

This starts Jaeger, Prometheus, and Grafana:

- Jaeger: `http://localhost:16686`
- Prometheus: `http://localhost:9090`
- Grafana: `http://localhost:3000`

### 3. Run the Server

```bash
dotnet run --project GrpcObservabilityDemo.Server
```

The server exposes:

- gRPC over HTTP/2 at `http://localhost:5000`
- Prometheus metrics over HTTP/1.1 at `http://localhost:5001/metrics`
- Trace export to Jaeger at `http://localhost:4317`

A separate metrics port keeps the existing HTTP/2-only gRPC endpoint unchanged.

### 4. Run the Client

Open another terminal in the project root and run:

```bash
dotnet run --project GrpcObservabilityDemo.Client
```

The client tests:

- Listing all products.
- Getting product ID `1` successfully.
- Handling missing product ID `99` with `NOT_FOUND`.

Run the client several times to generate more logs, traces, and metric measurements.

### 5. Stop the Application

Stop the server with `Ctrl+C`, then stop the monitoring services:

```bash
docker compose down
```

## Phase 3 – Logging

`ILogger<T>` is the built-in .NET interface for writing application logs. The server injects `ILogger<ProductServiceImpl>` into the product service.

| Log Level | Purpose |
|---|---|
| Information | Records requests and successful operations. |
| Warning | Records missing product IDs. |
| Error | Records unexpected exceptions. |

Logging uses structured properties, console output, and original exception details. Existing gRPC responses remain unchanged.

## Phase 4 – Distributed Tracing

A **trace** represents one request, and a **span** represents one operation within that trace.

- **OpenTelemetry** creates and exports traces.
- **ActivitySource** is the named factory for custom activities.
- **Activity** represents a running span and records its timing, attributes, status, and parent.
- **OTLP Exporter** sends completed spans to Jaeger using the OpenTelemetry Protocol.
- **Jaeger** stores traces and displays them in a web UI.

The server registers the service name `GrpcObservabilityDemo.Server` and the custom source `GrpcObservabilityDemo.Server.ProductService`.

| Custom activity | Attributes | Status |
|---|---|---|
| `ProductService.GetProduct` | `product.id`, `product.found` | `OK` when found; `ERROR` when missing |
| `ProductService.ListProducts` | `product.count` | `OK` when completed |

### View Traces in Jaeger

1. Run the server and client.
2. Open `http://localhost:16686`.
3. Select service `GrpcObservabilityDemo.Server`.
4. Click **Find Traces** and open a trace.

Inspect the Trace ID, Span ID, Parent Span ID, operation name, attributes, status, and duration. The custom activity appears as a child of the incoming gRPC server span.

The console client is not instrumented, so traces begin at the gRPC server.

## Phase 5 – Metrics

Metrics are numerical measurements collected over time. Unlike traces, which follow individual requests, metrics show totals, current values, and distributions.

### Metrics Instruments

The server uses `System.Diagnostics.Metrics` and a singleton `ProductServiceMetrics` class. Its `Meter` groups the custom instruments under `GrpcObservabilityDemo.Server.ProductService`.

| Instrument | Purpose | Example |
|---|---|---|
| **Counter** | Counts events; values only increase. | Total, successful, and failed requests |
| **Histogram** | Records the distribution of measurements. | Request duration in milliseconds |
| **ObservableGauge** | Reports the current value when collected. | Currently active requests |

Each request increments the total counter when it starts. When it finishes, a `finally` block records its outcome and duration, then decrements the active count. `Interlocked` and `Volatile` keep active request tracking thread-safe.

Only low-cardinality labels are used: `rpc.method` and `request.status`. Product IDs and Trace IDs are not metric labels.

### Exported Custom Metrics

| Prometheus metric | Meaning |
|---|---|
| `product_service_requests_total` | Requests started, labeled by RPC method |
| `product_service_request_results_total` | Completed requests, labeled by method and `success` or `failure` |
| `product_service_request_duration_milliseconds_*` | Duration histogram buckets, sum, and count |
| `product_service_requests_active` | Current active requests |

The OpenTelemetry Metrics pipeline also enables ASP.NET Core and .NET runtime instrumentation. Runtime metrics include:

- `dotnet_process_cpu_time_seconds_total`
- `dotnet_process_memory_working_set_bytes`
- `dotnet_gc_collections_total`
- `dotnet_thread_pool_thread_count`

The Prometheus exporter exposes these measurements at `/metrics`; it does not store them.

### Prometheus

Prometheus scrapes the server's metrics endpoint every five seconds and stores the collected time series.

`prometheus.yml` uses this target:

```text
host.docker.internal:5001
```

`host.docker.internal` allows the Prometheus container to reach the server running on the host. The scrape target is configured in `docker-compose.yml` and `prometheus.yml`.

To verify Prometheus:

1. Start the server and run the client.
2. Open `http://localhost:9090`.
3. Open **Status → Targets** and confirm `grpc-observability-demo` is **UP**.
4. Use **Query** to run an example:

```promql
sum(product_service_requests_total)
```

```promql
sum(product_service_request_results_total{request_status="success"})
```

```promql
sum(product_service_request_results_total{request_status="failure"})
```

```promql
product_service_requests_active
```

```promql
histogram_quantile(0.95, sum by (le, rpc_method) (rate(product_service_request_duration_milliseconds_bucket[5m])))
```

```promql
dotnet_process_memory_working_set_bytes
```

### Grafana

Grafana queries Prometheus and displays metrics as dashboard panels. Docker Compose automatically provisions:

- A Prometheus data source using `http://prometheus:9090`.
- The **Product Service Overview** dashboard in the **GrpcObservabilityDemo** folder.

Open `http://localhost:3000` and sign in with the default local credentials `admin` / `admin`. Open **Dashboards → GrpcObservabilityDemo → Product Service Overview**.

The dashboard contains:

1. Total gRPC requests.
2. Successful requests.
3. Failed requests.
4. Request duration (p95).
5. Active requests.
6. .NET working set memory.

To create another panel, open **Dashboards → New dashboard → Add visualization**, select **Prometheus**, enter a query, and click **Apply**.

### Troubleshooting

- **Prometheus target is down:** Confirm the server is running and `http://localhost:5001/metrics` returns metrics.
- **No custom metrics:** Run the client and wait at least one five-second scrape interval.
- **No active requests after the client exits:** This is expected; the gauge returns to zero when requests finish.
- **Grafana cannot query Prometheus:** Confirm the data source URL is `http://prometheus:9090`, not `localhost`.
- **Docker port is already allocated:** Run `docker ps` to find the container using the port.
- **No traces in Jaeger:** Confirm Jaeger is running and run the client again.

## Phase 6 – Learn and Test Logs

### Where Logs Are Written

The gRPC server runs directly on the host with `dotnet run`. Its `ILogger<T>` messages are written to the server terminal by the default .NET Console Logger. They are not written by the Jaeger, Prometheus, or Grafana containers.

### Log Levels

| Level | Use |
|---|---|
| Trace | Very detailed internal execution information. |
| Debug | Details useful while debugging, such as variable values. |
| Information | Normal events, such as a product request or successful result. |
| Warning | An unexpected but handled situation, such as a missing product. |
| Error | An operation failure or unexpected exception. |
| Critical | A serious failure that may make the service unavailable. |

This project currently uses Information, Warning, and Error.

### Test Application Logs

Run the server in one terminal:

```bash
dotnet run --project GrpcObservabilityDemo.Server
```

Run the client in another terminal:

```bash
dotnet run --project GrpcObservabilityDemo.Client
```

The client tests ID `1`, `ListProducts`, and missing ID `99`. A missing product is a handled business result: the server logs a Warning and returns `NOT_FOUND`.

To test an unhandled missing request, temporarily change the `selectedProduct` request ID from `1` to `99` in `GrpcObservabilityDemo.Client/Program.cs`. The client stops with an unhandled `RpcException` because this call is outside its `try` block. Restore ID `1` after the test.

Example server output:

```text
info: GrpcObservabilityDemo.Server.Services.ProductServiceImpl[0]
      GetProduct request received for product 1
info: GrpcObservabilityDemo.Server.Services.ProductServiceImpl[0]
      Product 1 found: Keyboard
warn: GrpcObservabilityDemo.Server.Services.ProductServiceImpl[0]
      Product 99 was not found
```

### Docker Container Logs

Use these commands to inspect the monitoring containers:

```bash
docker compose ps
docker compose logs
docker compose logs -f
```

`docker compose ps` lists container status. `docker compose logs` shows collected container logs, and `-f` follows new output. These commands show Jaeger, Prometheus, and Grafana logs, not the host-running gRPC server logs. Press `Ctrl+C` to stop following logs.

## Scope

The project demonstrates logs, traces, and metrics while preserving the original gRPC behavior. No Dockerfile or database is used.
