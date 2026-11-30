# dotnettelemetry

A .NET 10 gRPC project demonstrating application logging using `ILogger<T>`.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Project Structure

```text
dotnettelemetry/
├── GrpcObservabilityDemo.sln
├── GrpcObservabilityDemo.Server/
│   ├── Protos/products.proto
│   ├── Services/ProductServiceImpl.cs
│   └── Program.cs
├── GrpcObservabilityDemo.Client/
│   └── Program.cs
└── README.md
```
### 1. Restore and Build

```bash
dotnet restore
dotnet build
```

### 2. Run Server

```bash
dotnet run --project GrpcObservabilityDemo.Server
```

Server address: `http://localhost:5000`

### 3. Run Client

Open another terminal:

```bash
dotnet run --project GrpcObservabilityDemo.Client
```

The client tests:
- List all products.
- Get a product by ID.
- Handle missing products (`NOT_FOUND`).

## Phase 3 – Logging

Implemented application logging using the built-in `ILogger<ProductServiceImpl>`.

| Log Level | Purpose |
|---|---|
| Information | Record requests and successful operations |
| Warning | Record missing product IDs |
| Error | Record unexpected exceptions |

**Key features:**
- Structured logging.
- Console logging.
- Exception details and stack traces.
- Preserves existing gRPC responses.
