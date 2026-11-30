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

Run these commands from the project root.

### 1. Restore and Build

```bash
dotnet restore
dotnet build
```

### 2. Start Jaeger

```bash
docker compose up -d
```

Check that Jaeger is running:

```bash
docker compose ps
```

The Jaeger UI is available at `http://localhost:16686`.

### 3. Run the Server

```bash
dotnet run --project GrpcObservabilityDemo.Server
```

The gRPC server listens at `http://localhost:5000` and exports traces to Jaeger at `http://localhost:4317`.

### 4. Run the Client

Open another terminal in the project root and run:

```bash
dotnet run --project GrpcObservabilityDemo.Client
```

The client tests:

- Listing all products.
- Getting product ID `1`.
- Handling missing product ID `99` with `NOT_FOUND`.

Run the client again to create additional traces.

### 5. Stop Jaeger

When finished, stop the server with `Ctrl+C`, then run:

```bash
docker compose down
```

## Phase 3 – Logging

`ILogger<T>` is the built-in .NET interface for writing application logs. The server injects `ILogger<ProductServiceImpl>` into the product service to record requests and results.

| Log Level | Purpose |
|---|---|
| Information | Records requests and successful operations. |
| Warning | Records missing product IDs. |
| Error | Records unexpected exceptions. |

**Key features:**

- Structured logging with named properties.
- Console output for local debugging.
- Exception details and stack traces.
- Existing gRPC responses remain unchanged.

## Phase 4 – Distributed Tracing

Distributed tracing shows how operations are connected and how long each operation takes. A **trace** represents one request, and a **span** represents one operation within that trace.

### OpenTelemetry

OpenTelemetry provides the APIs, SDK, and instrumentation used to create and export traces. In this project, ASP.NET Core instrumentation creates a span for each incoming gRPC request.

The server is registered in `Program.cs` with the service name `GrpcObservabilityDemo.Server`.

### ActivitySource and Activity

`ActivitySource` is a named factory for creating custom activities. The Product Service uses the source name:

```text
GrpcObservabilityDemo.Server.ProductService
```

An `Activity` represents a span while an operation is running. The service creates these custom activities:

| Activity | Important attributes | Status |
|---|---|---|
| `ProductService.GetProduct` | `product.id`, `product.found` | `OK` when found; `ERROR` when missing |
| `ProductService.ListProducts` | `product.count` | `OK` when completed successfully |

Each custom activity becomes a child of the incoming gRPC server activity. Disposing an activity completes the span and records its duration. Unexpected exceptions are also attached to the activity.

### OTLP Exporter

The **OTLP Exporter** sends completed spans from the application to a tracing backend using the OpenTelemetry Protocol.

The server exports to `http://localhost:4317`. This address works because the server runs on the host and Docker publishes Jaeger's OTLP gRPC port to the host.

### Jaeger

Jaeger receives and stores traces, then displays them in a web UI. Docker Compose runs Jaeger with these ports:

| Port | Purpose |
|---:|---|
| `16686` | Jaeger UI |
| `4317` | OTLP gRPC receiver |
| `4318` | OTLP HTTP receiver |

The default local setup uses in-memory storage, so traces are removed when the Jaeger container is recreated.

If Docker reports that a port is already allocated, run `docker ps` to check for another Jaeger instance using the same ports.

### View Traces

1. Start Jaeger, the server, and the client using the commands above.
2. Open `http://localhost:16686`.
3. In **Search**, select the service `GrpcObservabilityDemo.Server`.
4. Click **Find Traces**.
5. Open a trace to inspect its timeline and spans.

For each trace, you can inspect:

- **Trace ID:** Identifies all spans belonging to one request.
- **Span ID:** Identifies one operation.
- **Parent Span ID:** Connects a custom activity to its incoming gRPC request.
- **Operation name:** For example, `ProductService.GetProduct`.
- **Attributes:** Product ID, found result, or product count.
- **Status:** `OK` or `ERROR`.
- **Duration:** The time taken by the operation.

The console client is not instrumented in this phase. Traces begin at the gRPC server; client-to-server trace propagation and multi-service tracing are not demonstrated.

## Scope

The project currently demonstrates logging and distributed tracing. Metrics and Phase 5 are not implemented.
