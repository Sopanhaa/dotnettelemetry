# GrpcObservabilityDemo

A small ASP.NET Core gRPC server and console client built with .NET 10. This is Phase 2 of the observability demo and contains only the gRPC communication; OpenTelemetry, metrics, and Jaeger are intentionally not included.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Project structure

```text
GrpcObservabilityDemo/
├── GrpcObservabilityDemo.sln
├── GrpcObservabilityDemo.Server/
│   ├── Program.cs
│   ├── Protos/
│   │   └── products.proto
│   └── Services/
│       └── ProductServiceImpl.cs
└── GrpcObservabilityDemo.Client/
    └── Program.cs
```

The server exposes `ProductService` over unencrypted HTTP/2 on `localhost:5000`. The sample in-memory catalog contains Keyboard ($35.50), Mouse ($18.00), and Monitor ($159.99). Requesting an unknown product ID returns the gRPC `NOT_FOUND` status.

## Restore and build

From the solution directory, run:

```bash
dotnet restore GrpcObservabilityDemo.sln
dotnet build GrpcObservabilityDemo.sln
```

## Run and test

Start the server in one terminal:

```bash
dotnet run --project GrpcObservabilityDemo.Server
```

Wait until the server reports that it is listening on `http://localhost:5000`, then run the client in a second terminal:

```bash
dotnet run --project GrpcObservabilityDemo.Client
```

The client lists all products, gets product ID `1`, and requests the invalid product ID `999` to verify the error response. Expected client output:

```text
Products:
- ID: 1, Name: Keyboard, Price: $35.50
- ID: 2, Name: Mouse, Price: $18.00
- ID: 3, Name: Monitor, Price: $159.99

Product with ID 1:
- ID: 1, Name: Keyboard, Price: $35.50

Product with ID 999: NotFound - Product with ID 999 was not found.
```

## Implementation notes

- `products.proto` is the shared contract. The server generates server stubs from it, while the client links to the same file and generates client stubs.
- Kestrel is configured explicitly for HTTP/2 without TLS on port 5000, allowing the local .NET client to connect over cleartext HTTP/2.
- `ProductServiceImpl` uses a static in-memory product list and throws `RpcException` with `StatusCode.NotFound` for unknown IDs.
- No database or observability components are required for this phase.
