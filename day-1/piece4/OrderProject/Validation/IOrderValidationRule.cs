namespace OrderProject.Validation;

public interface IOrderValidationRule
{
    OrderValidationFailure? Validate(OrderValidationContext context);
}
