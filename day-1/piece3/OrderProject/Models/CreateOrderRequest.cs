namespace OrderProject.Models;

public class CreateOrderRequest
{
    public int CustomerId { get; set; }
    public List<CreateOrderItemRequest>? Items { get; set; } = new();
    public string PaymentMethod { get; set; } = string.Empty;
    public string? PaymentInformation { get; set; }
    public decimal TaxRate { get; set; }
}

public class CreateOrderItemRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}
