using OrderProject.Services;

namespace OrderProject.Validation;

public sealed class InventoryAvailabilityValidationRule : IOrderValidationRule
{
    public OrderValidationFailure? Validate(OrderValidationContext context)
    {
        if (context.ProductsById is null)
        {
            return null;
        }

        var productsById = context.ProductsById;
        var requestedQuantities = context.Request.Items!
            .GroupBy(item => item.ProductId)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(item => (long)item.Quantity));

        foreach (var requestedQuantity in requestedQuantities)
        {
            if (productsById[requestedQuantity.Key].StockQuantity < requestedQuantity.Value)
            {
                return new OrderValidationFailure(
                    OrderCreationOutcome.InsufficientInventory,
                    "insufficient_inventory",
                    $"Insufficient inventory for product {requestedQuantity.Key}.");
            }
        }

        return null;
    }
}
