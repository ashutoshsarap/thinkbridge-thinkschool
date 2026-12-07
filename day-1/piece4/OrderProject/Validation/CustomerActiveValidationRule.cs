using OrderProject.Services;

namespace OrderProject.Validation;

public sealed class CustomerActiveValidationRule : IOrderValidationRule
{
    public OrderValidationFailure? Validate(OrderValidationContext context)
    {
        if (context.Customer is null)
        {
            return null;
        }

        if (!context.Customer.IsActive)
        {
            return new OrderValidationFailure(
                OrderCreationOutcome.CustomerInactive,
                "customer_inactive",
                "Customer is inactive.");
        }

        return null;
    }
}
