# dotnettelemetry

A small .NET 10 gRPC server and console client demonstrating application logging with `ILogger<T>`.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Project Structure

```text
dotnettelemetry/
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

### 2. Run the Server

```bash
dotnet run --project GrpcObservabilityDemo.Server
```

The server listens at `http://localhost:5000`.

### 3. Run the Client

Open another terminal in the project root and run:

```bash
dotnet run --project GrpcObservabilityDemo.Client
```

The client tests:

- Listing all products.
- Getting product ID `1`.
- Handling missing product ID `99` with `NOT_FOUND`.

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
