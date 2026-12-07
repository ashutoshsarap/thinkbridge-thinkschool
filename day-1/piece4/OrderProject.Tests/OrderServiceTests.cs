using OrderProject.Data;
using OrderProject.Models;
using OrderProject.Services;
using OrderProject.Validation;
using Xunit;
using OrderProject.Repositories;


namespace OrderProject.Tests;

public class OrderServiceTests
{
    
    private static readonly IOrderValidationRule[] ValidationRules =
    [
        new RequestShapeValidationRule(),
        new CustomerActiveValidationRule(),
        new CustomerEmailValidationRule(),
        new InventoryAvailabilityValidationRule()
    ];

    [Fact]
    public async Task CreateOrderAsync_WhenCustomerDoesNotExist_DoesNotSaveOrder()
    {
        var repository = new FakeOrderRepository();
        var service = new OrderService(repository, ValidationRules);

        var result = await service.CreateOrderAsync(CreateRequest(), CancellationToken.None);

        Assert.Equal(OrderCreationOutcome.CustomerNotFound, result.Outcome);
        Assert.Equal("customer_not_found", result.Response.ErrorCode);
        Assert.Null(repository.SavedOrder);
        Assert.Equal(0, repository.SaveCount);
    }

    // Test: validation rejects orders with negative quantity
    [Fact]
    public async Task CreateOrderAsync_WhenQuantityIsNegative_RejectsWithoutSavingOrder()
    {
        var product = new Product { Id = 7, Name = "Widget", Price = 10m, StockQuantity = 2 };
        var repository = new FakeOrderRepository
        {
            Customer = ValidCustomer(),
            Products = [product]
        };
        var service = new OrderService(repository, ValidationRules);
        var request = CreateRequest();
        request.Items =
        [
            new CreateOrderItemRequest { ProductId = product.Id, Quantity = -1 }
        ];

        var result = await service.CreateOrderAsync(request, CancellationToken.None);

        Assert.NotEqual(OrderCreationOutcome.Created, result.Outcome);
        Assert.Equal(2, product.StockQuantity);
        Assert.Null(repository.SavedOrder);
        Assert.Equal(0, repository.SaveCount);
    }

    //Test: validation rejects orders with duplicate lines exceeding stock
    [Fact]
    public async Task CreateOrderAsync_WhenDuplicateLinesExceedStock_RejectsWithoutChangingInventory()
    {
        var product = new Product { Id = 7, Name = "Widget", Price = 10m, StockQuantity = 2 };
        var repository = new FakeOrderRepository
        {
            Customer = ValidCustomer(),
            Products = [product]
        };
        var service = new OrderService(repository, ValidationRules);
        var request = CreateRequest();
        request.Items =
        [
            new CreateOrderItemRequest { ProductId = product.Id, Quantity = 1 },
            new CreateOrderItemRequest { ProductId = product.Id, Quantity = 2 }
        ];

        var result = await service.CreateOrderAsync(request, CancellationToken.None);

        Assert.Equal(OrderCreationOutcome.InsufficientInventory, result.Outcome);
        Assert.Equal(2, product.StockQuantity);
        Assert.Null(repository.SavedOrder);
        Assert.Equal(0, repository.SaveCount);
    }

    // Test: validation accepts valid orders and deducts stock correctly
    [Fact]
    public async Task CreateOrderAsync_WhenOrderIsValid_CalculatesTotalAndDeductsExactQuantity()
    {
        var product = new Product { Id = 7, Name = "Widget", Price = 25m, StockQuantity = 8 };
        var repository = new FakeOrderRepository
        {
            Customer = ValidCustomer(),
            Products = [product]
        };
        var service = new OrderService(repository, ValidationRules);
        var request = CreateRequest();
        request.PaymentMethod = "CARD";
        request.PaymentInformation = "payment details provided";
        request.Items =
        [
            new CreateOrderItemRequest { ProductId = product.Id, Quantity = 3 }
        ];

        var result = await service.CreateOrderAsync(request, CancellationToken.None);

        Assert.Equal(OrderCreationOutcome.Created, result.Outcome);
        Assert.Equal(75m, result.Response.Subtotal);
        Assert.Equal(81m, result.Response.TotalAmount);
        Assert.Equal(5, product.StockQuantity);
        Assert.Equal("Pending", result.Response.PaymentStatus);
        Assert.Equal(3, Assert.Single(repository.SavedOrder!.OrderItems).Quantity);
        Assert.Equal(1, repository.SaveCount);
    }

    private static CreateOrderRequest CreateRequest() =>
        new()
        {
            CustomerId = 11,
            Items = [new CreateOrderItemRequest { ProductId = 7, Quantity = 1 }],
            PaymentMethod = "cash"
        };

    private static Customer ValidCustomer() =>
        new()
        {
            Id = 11,
            Name = "Sample Customer",
            Email = "customer@example.test",
            IsActive = true
        };

    private sealed class FakeOrderRepository : IOrderRepository
    {
        public Customer? Customer { get; init; }
        public IReadOnlyList<Product> Products { get; init; } = [];
        public Order? SavedOrder { get; private set; }
        public int SaveCount { get; private set; }

        public Task<Customer?> GetCustomerByIdAsync(
            int customerId,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(Customer?.Id == customerId ? Customer : null);
        }

        public Task<IReadOnlyList<Product>> GetProductsByIdsAsync(
            IReadOnlyCollection<int> productIds,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            IReadOnlyList<Product> matchingProducts = Products
                .Where(product => productIds.Contains(product.Id))
                .ToArray();
            return Task.FromResult(matchingProducts);
        }

        public Task SaveOrderAsync(Order order, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SavedOrder = order;
            SavedOrder.Id = 1;
            SaveCount++;
            return Task.CompletedTask;
        }
    }
}
