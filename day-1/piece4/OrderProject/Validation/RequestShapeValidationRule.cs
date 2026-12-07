using OrderProject.Services;

namespace OrderProject.Validation;

public sealed class RequestShapeValidationRule : IOrderValidationRule
{
    public OrderValidationFailure? Validate(OrderValidationContext context)
    {
        var request = context.Request;

        if (request.CustomerId <= 0 ||
            request.Items is null ||
            request.Items.Count == 0 ||
            string.IsNullOrWhiteSpace(request.PaymentMethod) ||
            request.Items.Any(item => item is null || item.ProductId <= 0 || item.Quantity <= 0))
        {
            return new OrderValidationFailure(
                OrderCreationOutcome.InvalidRequest,
                "invalid_order",
                "The order request is invalid.");
        }

        return null;
    }
}
