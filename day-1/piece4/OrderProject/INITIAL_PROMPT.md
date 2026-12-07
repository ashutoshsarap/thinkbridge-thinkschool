# Initial implementation prompt

I have already created a basic ASP.NET Core 10 Web API project.
`C:\Users\user\source\repos\thinkschool\day-1\piece3\OrderProject`

I want you to generate a deliberately poorly designed Order Management API as part of a code review and refactoring exercise.

**Important: This is Step 1 only. Do not refactor, optimize, or improve the implementation.**

First, inspect my existing project structure and configuration. Work inside the existing project instead of creating a new project.

## 1. Project Dependencies and Setup

Install all necessary NuGet packages required for this implementation.

Use the following dependencies:

- `Microsoft.EntityFrameworkCore`
- `Microsoft.EntityFrameworkCore.Sqlite`
- `Microsoft.EntityFrameworkCore.Design`

Requirements:

- Configure Entity Framework Core with SQLite.
- Add the SQLite connection string to `appsettings.json`.
- Register the DbContext in the application's dependency injection container.
- Create the necessary database context.
- Configure the application to use the existing ASP.NET Core project structure.
- Ensure the project builds successfully.
Do not introduce unnecessary third-party libraries.

## 2. Database Models

Create the following entities with appropriate properties and relationships.

**Customer**

- Id
- Name
- Email
- IsActive

**Product**

- Id
- Name
- Price
- StockQuantity

**Order**

- Id
- CustomerId
- Customer
- OrderDate
- SubTotal
- Discount
- Tax
- TotalAmount
- Status
- PaymentStatus
- OrderItems

**OrderItem**

- Id
- OrderId
- Order
- ProductId
- Product
- Quantity
- UnitPrice
- TotalPrice

Use appropriate primary keys, foreign keys, and navigation properties.
Keep the models simple and suitable for an Order Management API.

## 3. Main Controller

Create a file named `OrderController.cs`.

Implement one large endpoint:

`POST /api/orders`

The action should handle the entire order creation workflow.

Accept a request containing:

- Customer ID
- Product IDs
- Quantities
- Payment information

Implement the following operations inside the same controller action:

1. Validate the incoming request.
2. Retrieve the customer from the database.
3. Check whether the customer exists and is active.
4. Retrieve the requested products.
5. Check product availability and stock quantities.
6. Calculate the order subtotal.
7. Apply discounts.
8. Calculate applicable taxes.
9. Calculate the final order amount.
10. Create an order record.
11. Create individual order item records.
12. Update product inventory.
13. Update payment information.
14. Save all changes to SQLite.
15. Return an appropriate HTTP response containing order details.
All these operations must remain inside one controller action.

## 4. Deliberately Introduce Code Smells

The purpose is to generate code that I can analyze and refactor later.

### A. Mixing Responsibilities

- Put request validation, business logic, database access, calculations, and HTTP response construction inside the controller action.
- Do not create service or repository classes.
- Do not introduce separate business logic layers.
- Make the controller responsible for the entire workflow.

### B. Poor Exception Handling

- Include exactly four empty `catch { }` blocks.
- Swallow exceptions without logging, rethrowing, or handling them.
- Place them around different operations.

### C. Synchronous EF Core Operations

- Declare the controller action as `async`.
- Deliberately use synchronous EF Core methods such as:
  - `FirstOrDefault()`
  - `ToList()`
  - `SaveChanges()`
- Do not use EF Core asynchronous methods.
- This should create an identifiable inconsistency between the async action and synchronous database operations.

### D. Poor Response Design

- Make the controller action return `object`.
- Do not use strongly typed response models.
- Return anonymous objects with inconsistent properties.
- Mix different response shapes and HTTP status codes.

### E. Poor Code Organization

- Use deeply nested if/else conditions.
- Repeat validation and database access logic.
- Include unnecessary temporary variables.
- Use some poorly named variables.
- Include redundant conditions.
- Keep the entire workflow in one large method.

## 5. Introduce Subtle Bugs

**Off-by-one bug**

- Introduce an incorrect inventory or quantity calculation.

**Null dereference**

- Access a potentially null customer, product, or related entity without checking for null in at least one execution path.
You may introduce one additional subtle bug involving discount or tax calculations.

Important:

- Do not add comments identifying the bugs.
- Do not intentionally introduce compilation errors.
- The application should remain buildable.

## 6. Keep the Implementation Refactorable

Although the implementation must be deliberately bad, keep the business workflow understandable.

I will later refactor this implementation into:

Controller → Service → Repository → EF Core → SQLite

I will also need to:

- Introduce dependency injection for services and repositories.
- Extract business logic into an OrderService.
- Extract database operations into an OrderRepository.
- Replace synchronous database calls with asynchronous EF Core operations.
- Propagate CancellationToken through all layers.
- Replace empty catch blocks with appropriate exception handling.
- Introduce strongly typed request and response models.
- Write three unit tests.
- Write one integration test using WebApplicationFactory.

Therefore:

- Keep the business operations logically identifiable.
- Use recognizable entities and relationships.
- Avoid unnecessarily complicated business rules.
- Keep the order creation workflow deterministic enough to test.
- Do not implement any of these refactoring requirements now.

## 7. Database Initialization

- Configure EF Core migrations support.
- Create the initial database migration if the project is ready for it.
- Use SQLite as the database provider.
- Do not use `EnsureCreated()` as a replacement for migrations.
- Keep database initialization straightforward.

## 8. Testing

- Do not create unit tests.
- Do not create integration tests.
- Do not create a test project.
- Do not add testing packages at this stage.

## 9. Files to Create or Modify

Work with the existing project and create or modify only the necessary files.

Expected structure:

```text
OrderApi/
├── Controllers/
│   └── OrderController.cs
├── Models/
│   ├── Customer.cs
│   ├── Product.cs
│   ├── Order.cs
│   └── OrderItem.cs
├── Data/
│   └── OrderDbContext.cs
├── Migrations/
├── appsettings.json
├── Program.cs
├── INITIAL_PROMPT.md
└── OrderApi.csproj
```

You may adjust namespaces and folder names to match my existing project.

## 10. Final Constraints

- Target .NET 10.
- Approximately 300 lines in `OrderController.cs`.
- Exactly four empty catch blocks.
- One giant POST endpoint.
- Return type must be `object`.
- Synchronous EF Core calls inside an async action.
- At least 10 subtle bugs and smells.
- Zero tests.
- No service layer.
- No repository layer.
- No refactoring or optimization.

Before finishing:

1. Confirm the required NuGet packages are installed.
2. Confirm the SQLite DbContext is registered.
3. Confirm the controller route is `/api/orders`.
4. Confirm the controller action contains the requested bad practices.
5. Confirm the project builds successfully.
Do not identify the code smells or explain the bugs.

**Generate and save the deliberately bad implementation as-is. I will review and refactor it myself in the next steps.**
