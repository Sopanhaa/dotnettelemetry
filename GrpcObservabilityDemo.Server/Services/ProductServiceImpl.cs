using System.Diagnostics;
using Grpc.Core;
using GrpcObservabilityDemo.Contracts;

namespace GrpcObservabilityDemo.Server.Services;

public sealed class ProductServiceImpl : ProductService.ProductServiceBase
{
    public const string ActivitySourceName = "GrpcObservabilityDemo.Server.ProductService";

    private static readonly ActivitySource ActivitySource = new(ActivitySourceName);

    private static readonly ProductReply[] Products =
    [
        new() { Id = 1, Name = "Keyboard", Price = 35.50 },
        new() { Id = 2, Name = "Mouse", Price = 18.00 },
        new() { Id = 3, Name = "Monitor", Price = 159.99 }
    ];

    private readonly ILogger<ProductServiceImpl> _logger;

    public ProductServiceImpl(ILogger<ProductServiceImpl> logger)
    {
        _logger = logger;
    }

    public override Task<ProductReply> GetProduct(
        GetProductRequest request,
        ServerCallContext context)
    {
        using var activity = ActivitySource.StartActivity("ProductService.GetProduct");
        activity?.SetTag("product.id", request.Id);

        try
        {
            _logger.LogInformation(
                "GetProduct request received for product {ProductId}",
                request.Id);

            var product = Products.FirstOrDefault(product => product.Id == request.Id);

            if (product is null)
            {
                activity?.SetTag("product.found", false);
                activity?.SetStatus(ActivityStatusCode.Error, "Product not found");

                _logger.LogWarning(
                    "Product {ProductId} was not found",
                    request.Id);

                throw new RpcException(
                    new Status(StatusCode.NotFound, $"Product with ID {request.Id} was not found."));
            }

            activity?.SetTag("product.found", true);
            activity?.SetStatus(ActivityStatusCode.Ok);

            _logger.LogInformation(
                "Product {ProductId} found: {ProductName}",
                product.Id,
                product.Name);

            return Task.FromResult(product);
        }
        catch (Exception exception) when (exception is not RpcException)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            activity?.AddException(exception);

            _logger.LogError(
                exception,
                "Unexpected error while getting product {ProductId}",
                request.Id);
            throw;
        }
    }

    public override Task<ProductListReply> ListProducts(
        ListProductsRequest request,
        ServerCallContext context)
    {
        using var activity = ActivitySource.StartActivity("ProductService.ListProducts");

        try
        {
            _logger.LogInformation("ListProducts request received");

            var reply = new ProductListReply();
            reply.Products.AddRange(Products);

            activity?.SetTag("product.count", reply.Products.Count);
            activity?.SetStatus(ActivityStatusCode.Ok);

            _logger.LogInformation(
                "ListProducts returning {ProductCount} products",
                reply.Products.Count);

            return Task.FromResult(reply);
        }
        catch (Exception exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            activity?.AddException(exception);

            _logger.LogError(exception, "Unexpected error while listing products");
            throw;
        }
    }
}
