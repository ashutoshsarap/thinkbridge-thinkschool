using Microsoft.AspNetCore.Mvc;
using OrderProject.Models;
using OrderProject.Services;

namespace OrderProject.Controllers;

[ApiController]
[Route("api/orders")]
public class OrderController(IOrderService orderService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateOrderResponse>> CreateOrder(
        [FromBody] CreateOrderRequest? request,
        CancellationToken cancellationToken)
    {
        if (request == null)
        {
            return BadRequest(Failure("request_required", "Request is required."));
        }

        if (request.CustomerId <= 0)
        {
            return BadRequest(Failure("invalid_customer_id", "Customer ID must be positive."));
        }

        if (request.Items == null)
        {
            return BadRequest(Failure("items_required", "Order items are required."));
        }

        if (request.Items.Count == 0)
        {
            return BadRequest(Failure("items_required", "At least one order item is required."));
        }

        if (string.IsNullOrWhiteSpace(request.PaymentMethod))
        {
            return BadRequest(Failure("payment_method_required", "Payment method is required."));
        }

        if (request.Items.Any(item => item is null || item.ProductId <= 0 || item.Quantity <= 0))
        {
            return BadRequest(Failure(
                "invalid_order_item",
                "Each product ID and quantity must be positive."));
        }

        var result = await orderService.CreateOrderAsync(request, cancellationToken);

        return result.Outcome switch
        {
            OrderCreationOutcome.Created =>
                Created($"/api/orders/{result.Response.OrderId}", result.Response),
            OrderCreationOutcome.CustomerNotFound => NotFound(result.Response),
            OrderCreationOutcome.ProductNotFound => NotFound(result.Response),
            OrderCreationOutcome.InsufficientInventory => Conflict(result.Response),
            OrderCreationOutcome.CustomerInactive => BadRequest(result.Response),
            OrderCreationOutcome.CustomerEmailMissing => BadRequest(result.Response),
            OrderCreationOutcome.InvalidRequest => BadRequest(result.Response),
            _ => throw new InvalidOperationException($"Unsupported order outcome: {result.Outcome}.")
        };
    }

    private static CreateOrderResponse Failure(string errorCode, string message) =>
        new()
        {
            ErrorCode = errorCode,
            Message = message
        };
}
