using OrderProject.Services;

namespace OrderProject.Validation;

public sealed record OrderValidationFailure(
    OrderCreationOutcome Outcome,
    string ErrorCode,
    string Message);
