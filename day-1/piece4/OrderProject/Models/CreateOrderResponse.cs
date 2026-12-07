namespace OrderProject.Models;

public class CreateOrderResponse
{
    public int? OrderId { get; init; }
    public string? Customer { get; init; }
    public decimal? Subtotal { get; init; }
    public decimal? DiscountAmount { get; init; }
    public decimal? TaxAmount { get; init; }
    public decimal? TotalAmount { get; init; }
    public string? PaymentStatus { get; init; }
    public string? PaymentMethod { get; init; }
    public int? ItemCount { get; init; }
    public string? ErrorCode { get; init; }
    public string? Message { get; init; }
}
