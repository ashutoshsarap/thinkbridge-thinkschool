using OrderProject.Models;

namespace OrderProject.Services;

public interface IOrderService
{
    Task<OrderCreationResult> CreateOrderAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken);
}
