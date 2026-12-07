using Microsoft.EntityFrameworkCore;
using OrderProject.Models;
using OrderProject.Data;

namespace OrderProject.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly OrderDbContext _dbContext;

    public OrderRepository(OrderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Customer?> GetCustomerByIdAsync(
        int customerId,
        CancellationToken cancellationToken)
    {
        Customer? customer = await _dbContext.Customers
            .FirstOrDefaultAsync(
                c => c.Id == customerId,
                cancellationToken);

        return customer;
    }

    public async Task<IReadOnlyList<Product>> GetProductsByIdsAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken)
    {
        List<Product> products = await _dbContext.Products
            .Where(p => productIds.Contains(p.Id))
            .ToListAsync(cancellationToken);

        return products;
    }

    public async Task SaveOrderAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        _dbContext.Orders.Add(order);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
