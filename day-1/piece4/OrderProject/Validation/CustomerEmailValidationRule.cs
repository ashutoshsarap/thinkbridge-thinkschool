using OrderProject.Services;

namespace OrderProject.Validation;

public sealed class CustomerEmailValidationRule : IOrderValidationRule
{
    public OrderValidationFailure? Validate(OrderValidationContext context)
    {
        if (context.Customer is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(context.Customer.Email))
        {
            return new OrderValidationFailure(
                OrderCreationOutcome.CustomerEmailMissing,
                "customer_email_missing",
                "Customer does not have an email address.");
        }

        return null;
    }
}
