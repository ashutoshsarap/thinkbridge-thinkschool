using OrderProject.Data;
using OrderProject.Models;
using OrderProject.Repositories;

namespace OrderProject.Services;

public class OrderService(IOrderRepository orderRepository) : IOrderService
{
    public async Task<OrderCreationResult> CreateOrderAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (request.CustomerId <= 0 ||
            request.Items is null ||
            request.Items.Count == 0 ||
            string.IsNullOrWhiteSpace(request.PaymentMethod) ||
            request.Items.Any(item => item is null || item.ProductId <= 0 || item.Quantity <= 0))
        {
            return Rejected(
                OrderCreationOutcome.InvalidRequest,
                "invalid_order",
                "The order request is invalid.");
        }

        var customer = await orderRepository.GetCustomerByIdAsync(
            request.CustomerId,
            cancellationToken);

        if (customer is null)
        {
            return Rejected(
                OrderCreationOutcome.CustomerNotFound,
                "customer_not_found",
                "Customer was not found.");
        }

        if (!customer.IsActive)
        {
            return Rejected(
                OrderCreationOutcome.CustomerInactive,
                "customer_inactive",
                "Customer is inactive.");
        }

        if (string.IsNullOrWhiteSpace(customer.Email))
        {
            return Rejected(
                OrderCreationOutcome.CustomerEmailMissing,
                "customer_email_missing",
                "Customer does not have an email address.");
        }

        var productIds = request.Items
            .Select(item => item.ProductId)
            .Distinct()
            .ToArray();
        var products = await orderRepository.GetProductsByIdsAsync(
            productIds,
            cancellationToken);
        var productsById = products.ToDictionary(product => product.Id);
        var missingProductIds = productIds
            .Where(productId => !productsById.ContainsKey(productId))
            .ToArray();

        if (missingProductIds.Length > 0)
        {
            return Rejected(
                OrderCreationOutcome.ProductNotFound,
                "product_not_found",
                $"Product(s) not found: {string.Join(", ", missingProductIds)}.");
        }

        var requestedQuantities = request.Items
            .GroupBy(item => item.ProductId)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(item => (long)item.Quantity));

        foreach (var requestedQuantity in requestedQuantities)
        {
            if (productsById[requestedQuantity.Key].StockQuantity < requestedQuantity.Value)
            {
                return Rejected(
                    OrderCreationOutcome.InsufficientInventory,
                    "insufficient_inventory",
                    $"Insufficient inventory for product {requestedQuantity.Key}.");
            }
        }

        var orderItems = new List<OrderItem>(request.Items.Count);
        decimal subtotal = 0;

        foreach (var line in request.Items)
        {
            var product = productsById[line.ProductId];
            var lineTotal = product.Price * line.Quantity;
            subtotal += lineTotal;
            orderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                Product = product,
                Quantity = line.Quantity,
                UnitPrice = product.Price,
                TotalPrice = lineTotal
            });
        }

        foreach (var requestedQuantity in requestedQuantities)
        {
            productsById[requestedQuantity.Key].StockQuantity -= (int)requestedQuantity.Value;
        }

        var discount = CalculateDiscount(subtotal);
        var taxRate = NormalizeTaxRate(request.TaxRate);
        var tax = (subtotal - discount) * taxRate;
        var total = subtotal - discount + tax;
        var paymentMethod = request.PaymentMethod.Trim();
        var paymentStatus = string.Equals(
            paymentMethod,
            "cash",
            StringComparison.OrdinalIgnoreCase)
            ? "Due"
            : "Pending";

        var order = new Order
        {
            CustomerId = customer.Id,
            Customer = customer,
            OrderDate = DateTime.UtcNow,
            SubTotal = subtotal,
            Discount = discount,
            Tax = tax,
            TotalAmount = total,
            Status = "Processing",
            PaymentStatus = paymentStatus,
            PaymentMethod = paymentMethod,
            OrderItems = orderItems
        };

        await orderRepository.SaveOrderAsync(order, cancellationToken);

        return new OrderCreationResult(
            OrderCreationOutcome.Created,
            new CreateOrderResponse
            {
                OrderId = order.Id,
                Customer = customer.Name,
                Subtotal = subtotal,
                DiscountAmount = discount,
                TaxAmount = tax,
                TotalAmount = total,
                PaymentStatus = paymentStatus,
                PaymentMethod = paymentMethod,
                ItemCount = orderItems.Count
            });
    }

    private static decimal CalculateDiscount(decimal subtotal)
    {
        if (subtotal > 1000)
        {
            return subtotal * 0.10m;
        }
        else if (subtotal > 500)
        {
            return subtotal * 0.05m;
        }
        else
        {
            return 0;
        }
    }

    private static decimal NormalizeTaxRate(decimal taxRate)
    {
        if (taxRate <= 0)
        {
            return 0.08m;
        }

        return taxRate > 1 ? taxRate / 100 : taxRate;
    }

    private static OrderCreationResult Rejected(
        OrderCreationOutcome outcome,
        string errorCode,
        string message) =>
        new(
            outcome,
            new CreateOrderResponse
            {
                ErrorCode = errorCode,
                Message = message
            });
}
