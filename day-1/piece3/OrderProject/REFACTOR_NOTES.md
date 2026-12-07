Architectural smell : 

1. Controller Doing Too Much
Problem: The controller handles almost everything related to creating an order. It validates the request, fetches customers and products, calculates prices, updates stock, handles payment status, saves the order, and builds the response

Problem : Having all this logic in one place makes the controller difficult to maintain. Even a small change in the order workflow could affect other parts of the application.

Fix : Keep the controller responsible for handling HTTP requests and responses. Move the actual order processing logic into OrderService and database operations into OrderRepository.

2. Controller Directly Accessing the Database
Problem: The controller directly uses OrderDbContext to fetch customers and products, create orders, and save changes.

Problem : This tightly couples the controller to EF Core. It also makes testing the order workflow more difficult because the business logic depends directly on database operations.

Fix : Inject OrderService into the controller and let it handle the workflow. Use OrderRepository for all database-related operations.
Code quality and maintainability issues

3. Inconsistent API Responses
Problem: The controller returns object and uses different response structures depending on the outcome. Some branches return BadRequest, others return NotFound, Conflict, Ok, 202, or Created, with different response properties.

Problem : Clients cannot expect a consistent response structure. They need to handle multiple different payload formats, which makes frontend integration more complicated.

Fix : Create proper request and response DTOs. Keep the response structure consistent and let the controller map service results to the appropriate HTTP status codes.

4. Duplicate Product Lines Are Treated as Missing Products
Problem: The code compares the number of products fetched from the database with the number of order lines in the request. If the same valid product appears twice, EF Core loads it only once, so the counts don't match.

Problem : A perfectly valid order containing multiple lines for the same product gets rejected with a NotFound response.

Fix : Handle product ID validation separately in OrderService. Decide whether duplicate product IDs should be rejected or supported, and validate them accordingly.

5. Unnecessary Repeated Calculations and Database Queries
Problem: The subtotal is calculated twice using subTotal and subtotalAgain. The controller also fetches the customer again even though it has already loaded the customer earlier.

Problem : Repeating the same work makes the code harder to maintain and introduces unnecessary database queries. If the calculation changes later, both places need to be updated.

Fix : Calculate each order value only once inside OrderService and reuse the customer data that has already been fetched.
Performance and asynchronous programming issues

6. Synchronous Database Calls Inside an Async Action
Problem: The controller method is marked async, but it uses synchronous EF Core methods such as FirstOrDefault(), ToList(), and SaveChanges(). The only await is on Task.CompletedTask.

Problem : Marking a method as async doesn't automatically make database operations asynchronous. These calls still block the request thread while waiting for the database.

Fix : Replace synchronous EF Core calls with FirstOrDefaultAsync(), ToListAsync(), and SaveChangesAsync(). Pass a CancellationToken through the controller, service, and repository.
Exception handling and reliability issues

7. Exceptions Are Being Silently Ignored
Problem: There are four catch blocks that simply ignore exceptions occurring during customer lookup, product lookup, calculations, and saving.

Problem : If something goes wrong, the application continues as if everything is fine. This can lead to incorrect results and makes debugging much harder because the actual error is never recorded.

Fix : Remove unnecessary try-catch blocks. If an exception needs to be handled, log it and handle it appropriately. Never silently ignore an error and continue processing the order.
Logical bugs

8. Customer Properties Are Accessed Before Checking for Null
Problem: The code accesses customer.Name and stores it in customerName before checking whether the customer actually exists.

Problem : If the requested customer ID doesn't exist, customer will be null, resulting in a NullReferenceException instead of the expected NotFound response.

Fix : Check whether the customer exists before accessing its properties. Move this validation into OrderService.

9. Incorrect Inventory Calculation
Problem: The stock availability check compares the available quantity against quantity - 1. The stock deduction also subtracts quantity - 1 instead of the actual requested quantity.

Problem : This creates incorrect inventory updates. For example, an order requesting two units can pass even when only one unit is available. Also, ordering one unit doesn't reduce the stock at all.

Fix : Compare available stock against the full requested quantity and deduct exactly that quantity once the order is validated.

10. Payment Is Marked as Successful Without Actual Confirmation
Problem: The code marks a card payment as Paid whenever PaymentInformation is not empty. It never verifies whether the payment was actually successful. There is also inconsistent handling of payment method casing.

Problem : An order can be marked as paid even when no actual payment has taken place. Different casing in the payment method can also lead to inconsistent results.

Fix : Validate the payment method and use an actual payment confirmation result before marking an order as paid. Keep payment-related decisions inside OrderService, not the controller.
Testing gaps

11. No Automated Tests for the Order Workflow
Problem: There are no automated tests covering order creation, input validation, inventory updates, payment status, or database persistence.

Problem : Changes to the order workflow could introduce bugs without anyone noticing. There is also no reliable way to verify that the existing functionality still works after refactoring.

Fix : Add three focused unit tests for OrderService covering the main business scenarios, along with one integration test using WebApplicationFactory to test the API and its database interactions.