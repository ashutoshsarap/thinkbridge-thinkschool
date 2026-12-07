using OrderProject.Data;
using OrderProject.Models;
using OrderProject.Repositories;
using OrderProject.Validation;

namespace OrderProject.Services;

public class OrderService(
    IOrderRepository orderRepository,
    IEnumerable<IOrderValidationRule> validationRules) : IOrderService
{
    public async Task<OrderCreationResult> CreateOrderAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var context = new OrderValidationContext { Request = request };

        var failure = Validate(context);
        if (failure is not null)
        {
            return Rejected(failure);
        }

        var customer = await orderRepository.GetCustomerByIdAsync(
            request.CustomerId,
            cancellationToken);

        if (customer is null)
        {
            return Rejected(new OrderValidationFailure(
                OrderCreationOutcome.CustomerNotFound,
                "customer_not_found",
                "Customer was not found."));
        }

        context = context with { Customer = customer };

        failure = Validate(context);
        if (failure is not null)
        {
            return Rejected(failure);
        }

        var items = request.Items!;
        var productIds = items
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
            return Rejected(new OrderValidationFailure(
                OrderCreationOutcome.ProductNotFound,
                "product_not_found",
                $"Product(s) not found: {string.Join(", ", missingProductIds)}."));
        }

        context = context with { ProductsById = productsById };

        failure = Validate(context);
        if (failure is not null)
        {
            return Rejected(failure);
        }

        var requestedQuantities = items
            .GroupBy(item => item.ProductId)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(item => (long)item.Quantity));

        var orderItems = new List<OrderItem>(items.Count);
        decimal subtotal = 0;

        foreach (var line in items)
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

    private OrderValidationFailure? Validate(OrderValidationContext context)
    {
        foreach (var rule in validationRules)
        {
            var failure = rule.Validate(context);
            if (failure is not null)
            {
                return failure;
            }
        }

        return null;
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

    private static OrderCreationResult Rejected(OrderValidationFailure failure) =>
        new(
            failure.Outcome,
            new CreateOrderResponse
            {
                ErrorCode = failure.ErrorCode,
                Message = failure.Message
            });
}
