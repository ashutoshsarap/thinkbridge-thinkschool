using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuotesApi.Data;
using QuotesApi.Models;

namespace QuotesApi.Tests.Api;

//Runs the real app against an isolated in-memory SQLite database
public sealed class QuotesApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _connection.Dispose();
    }
}

public sealed class CollectionEndpointsTests : IClassFixture<QuotesApiFactory>
{
    private readonly HttpClient _client;

    public CollectionEndpointsTests(QuotesApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<CollectionResponse> CreateCollectionAsync(string name = "Favourites")
    {
        var response = await _client.PostAsJsonAsync(
            "/api/collections",
            new { name, ownerId = "owner-1" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CollectionResponse>())!;
    }

    private async Task<int> CreateQuoteAsync()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/quotes",
            new { author = "Someone", text = "Something wise." });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<QuoteResponse>())!.Id;
    }

    [Fact]
    public async Task CreateCollection_ReturnsCreatedWithLocation()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/collections",
            new { name = "Morning reads", ownerId = "owner-1" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<CollectionResponse>())!;
        Assert.Equal("Morning reads", body.Name);
        Assert.Empty(body.Items);
        Assert.Equal($"/api/collections/{body.Id}", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task CreateCollection_WithInvalidName_ReturnsBadRequestProblem()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/collections",
            new { name = "ab", ownerId = "owner-1" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("between 3 and 80", problem!.Detail);
    }

    [Fact]
    public async Task AddAndRemoveItem_RoundTripsThroughDatabase()
    {
        var collection = await CreateCollectionAsync();
        var quoteId = await CreateQuoteAsync();

        var add = await _client.PostAsJsonAsync(
            $"/api/collections/{collection.Id}/items",
            new { quoteId });
        Assert.Equal(HttpStatusCode.OK, add.StatusCode);

        var afterAdd = await _client.GetFromJsonAsync<CollectionResponse>(
            $"/api/collections/{collection.Id}");
        Assert.Equal(quoteId, Assert.Single(afterAdd!.Items).QuoteId);

        var remove = await _client.DeleteAsync(
            $"/api/collections/{collection.Id}/items/{quoteId}");
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);

        var afterRemove = await _client.GetFromJsonAsync<CollectionResponse>(
            $"/api/collections/{collection.Id}");
        Assert.Empty(afterRemove!.Items);
    }

    [Fact]
    public async Task AddItem_Duplicate_ReturnsBadRequest()
    {
        var collection = await CreateCollectionAsync();
        var quoteId = await CreateQuoteAsync();
        var url = $"/api/collections/{collection.Id}/items";

        await _client.PostAsJsonAsync(url, new { quoteId });
        var duplicate = await _client.PostAsJsonAsync(url, new { quoteId });

        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
    }

    [Fact]
    public async Task AddItem_UnknownQuote_ReturnsNotFound()
    {
        var collection = await CreateCollectionAsync();

        var response = await _client.PostAsJsonAsync(
            $"/api/collections/{collection.Id}/items",
            new { quoteId = 999_999 });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddItem_UnknownCollection_ReturnsNotFound()
    {
        var quoteId = await CreateQuoteAsync();

        var response = await _client.PostAsJsonAsync(
            "/api/collections/999999/items",
            new { quoteId });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RemoveItem_NotInCollection_ReturnsNotFound()
    {
        var collection = await CreateCollectionAsync();

        var response = await _client.DeleteAsync(
            $"/api/collections/{collection.Id}/items/12345");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ExistingQuoteEndpoints_StillWork()
    {
        var quoteId = await CreateQuoteAsync();

        var get = await _client.GetAsync($"/api/quotes/{quoteId}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        var page = await _client.GetAsync("/api/quotes?page=1&size=10");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);

        var delete = await _client.DeleteAsync($"/api/quotes/{quoteId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }
}
