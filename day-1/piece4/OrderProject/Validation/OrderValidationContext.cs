using OrderProject.Models;

namespace OrderProject.Validation;

public sealed record OrderValidationContext
{
    public required CreateOrderRequest Request { get; init; }
    public Customer? Customer { get; init; }
    public IReadOnlyDictionary<int, Product>? ProductsById { get; init; }
}
