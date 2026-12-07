using OrderProject.Models;

namespace OrderProject.Repositories;

public interface IOrderRepository
{
    Task<Customer?> GetCustomerByIdAsync(int customerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Product>> GetProductsByIdsAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken);

    Task SaveOrderAsync(Order order, CancellationToken cancellationToken);
}
