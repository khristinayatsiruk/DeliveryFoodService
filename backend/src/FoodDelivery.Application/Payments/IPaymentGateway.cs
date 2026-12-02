namespace FoodDelivery.Application.Payments;

public interface IPaymentGateway
{
    Task<GatewayResult> ChargeAsync(decimal amount, string reference, string description, CancellationToken cancellationToken = default);
    Task<GatewayResult> RefundAsync(string transactionRef, decimal amount, CancellationToken cancellationToken = default);
}

public sealed record GatewayResult(bool Success, string? TransactionId, string? Error);
