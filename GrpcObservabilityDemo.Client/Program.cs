using System.Globalization;
using Grpc.Core;
using Grpc.Net.Client;
using GrpcObservabilityDemo.Contracts;

using var channel = GrpcChannel.ForAddress("http://localhost:5000");
var client = new ProductService.ProductServiceClient(channel);

var productList = await client.ListProductsAsync(new ListProductsRequest());

Console.WriteLine("Products:");
foreach (var product in productList.Products)
{
    PrintProduct(product);
}

var selectedProduct = await client.GetProductAsync(new GetProductRequest { Id = 1 });
Console.WriteLine("\nProduct with ID 1:");
PrintProduct(selectedProduct);

const int invalidProductId = 999;
try
{
    await client.GetProductAsync(new GetProductRequest { Id = invalidProductId });
    Console.WriteLine($"\nUnexpectedly found product with ID {invalidProductId}.");
}
catch (RpcException exception) when (exception.StatusCode == StatusCode.NotFound)
{
    Console.WriteLine($"\nProduct with ID {invalidProductId}: {exception.StatusCode} - {exception.Status.Detail}");
}

static void PrintProduct(ProductReply product)
{
    Console.WriteLine(string.Create(
        CultureInfo.InvariantCulture,
        $"- ID: {product.Id}, Name: {product.Name}, Price: ${product.Price:F2}"));
}
