using Microsoft.EntityFrameworkCore;
using OrderProject.Data;
using OrderProject.Services;
using OrderProject.Repositories;
using OrderProject.Validation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderService, OrderService>();

// Order matches the original validation sequence: request shape, then customer
// checks, then inventory. IEnumerable<IOrderValidationRule> preserves this
// registration order when resolved.
builder.Services.AddSingleton<IOrderValidationRule, RequestShapeValidationRule>();
builder.Services.AddSingleton<IOrderValidationRule, CustomerActiveValidationRule>();
builder.Services.AddSingleton<IOrderValidationRule, CustomerEmailValidationRule>();
builder.Services.AddSingleton<IOrderValidationRule, InventoryAvailabilityValidationRule>();

var app = builder.Build();

app.MapControllers();

app.Run();

public partial class Program { }
