using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrderProject.Data;
using OrderProject.Models;
using Xunit;

namespace OrderProject.Tests;

public class OrderCreationIntegrationTests
{
    [Fact]
    public async Task PostOrder_PersistsOrderAndDeductsInventory()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        using var factory = new OrderApiFactory(connection);
        using var client = factory.CreateClient();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
            dbContext.Customers.Add(new Customer
            {
                Id = 11,
                Name = "Sample Customer",
                Email = "customer@example.test",
                IsActive = true
            });
            dbContext.Products.Add(new Product
            {
                Id = 7,
                Name = "Widget",
                Price = 25m,
                StockQuantity = 8
            });
            await dbContext.SaveChangesAsync();
        }

        using var response = await client.PostAsJsonAsync(
            "/api/orders",
            new CreateOrderRequest
            {
                CustomerId = 11,
                Items = [new CreateOrderItemRequest { ProductId = 7, Quantity = 3 }],
                PaymentMethod = "card",
                PaymentInformation = "unverified payment information"
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CreateOrderResponse>();
        Assert.NotNull(body);
        Assert.True(body.OrderId > 0);
        Assert.Equal(75m, body.Subtotal);
        Assert.Equal(81m, body.TotalAmount);
        Assert.Equal(1, body.ItemCount);
        Assert.Equal("card", body.PaymentMethod);
        Assert.Equal("Pending", body.PaymentStatus);

        await using var verificationScope = factory.Services.CreateAsyncScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var savedOrder = await verificationDb.Orders
            .Include(order => order.OrderItems)
            .SingleAsync(order => order.Id == body.OrderId);
        var savedProduct = await verificationDb.Products.SingleAsync(product => product.Id == 7);

        Assert.Equal(75m, savedOrder.SubTotal);
        Assert.Equal(3, Assert.Single(savedOrder.OrderItems).Quantity);
        Assert.Equal(5, savedProduct.StockQuantity);
    }

    private sealed class OrderApiFactory(SqliteConnection connection) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<OrderDbContext>>();
                services.RemoveAll<OrderDbContext>();
                services.AddDbContext<OrderDbContext>(options => options.UseSqlite(connection));
            });
        }
    }
}
