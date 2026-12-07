using System.ComponentModel.DataAnnotations;

namespace QuotesApi.Models;

//Request body for creating a quote
public sealed record CreateQuoteRequest
{
    //The quote author's name
    [Required(ErrorMessage = "Author is required."), StringLength(100)]
    public string Author { get; init; } = string.Empty;

    //The text of the quote
    [Required(ErrorMessage = "Text is required."), StringLength(2000)]
    public string Text { get; init; } = string.Empty;
}

//A quote returned by the API
public sealed record QuoteResponse(int Id, string Author, string? Text);

//A page of quotes and its pagination metadata
public sealed record PagedQuotesResponse(
    IReadOnlyList<QuoteResponse> Items,
    int Page,
    int Size,
    int TotalCount);
