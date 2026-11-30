using Grpc.Core;
using GrpcObservabilityDemo.Contracts;

namespace GrpcObservabilityDemo.Server.Services;

public sealed class ProductServiceImpl : ProductService.ProductServiceBase
{
    private static readonly ProductReply[] Products =
    [
        new() { Id = 1, Name = "Keyboard", Price = 35.50 },
        new() { Id = 2, Name = "Mouse", Price = 18.00 },
        new() { Id = 3, Name = "Monitor", Price = 159.99 }
    ];

    public override Task<ProductReply> GetProduct(
        GetProductRequest request,
        ServerCallContext context)
    {
        var product = Products.FirstOrDefault(product => product.Id == request.Id);

        if (product is null)
        {
            throw new RpcException(
                new Status(StatusCode.NotFound, $"Product with ID {request.Id} was not found."));
        }

        return Task.FromResult(product);
    }

    public override Task<ProductListReply> ListProducts(
        ListProductsRequest request,
        ServerCallContext context)
    {
        var reply = new ProductListReply();
        reply.Products.AddRange(Products);

        return Task.FromResult(reply);
    }
}
