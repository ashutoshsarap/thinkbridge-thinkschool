using OrderProject.Models;

namespace OrderProject.Services;

public enum OrderCreationOutcome
{
    Created,
    InvalidRequest,
    CustomerNotFound,
    CustomerInactive,
    CustomerEmailMissing,
    ProductNotFound,
    InsufficientInventory
}

public sealed record OrderCreationResult(
    OrderCreationOutcome Outcome,
    CreateOrderResponse Response);
