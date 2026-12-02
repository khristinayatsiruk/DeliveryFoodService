using FoodDelivery.Application.Payments;

namespace FoodDelivery.Infrastructure.Payments;

public sealed class LiqPayGatewayAdapter : IPaymentGateway
{
    private const string Currency = "UAH";

    private readonly FakeLiqPayClient _client;

    public LiqPayGatewayAdapter(FakeLiqPayClient client)
    {
        _client = client;
    }

    public async Task<GatewayResult> ChargeAsync(decimal amount, string reference, string description, CancellationToken cancellationToken = default)
    {
        var response = await _client.SendAsync(
            new LiqPayRequest("pay", ToKopecks(amount), Currency, reference, description),
            cancellationToken);

        return response.Status == "success"
            ? new GatewayResult(true, response.PaymentId, null)
            : new GatewayResult(false, null, response.ErrDescription ?? response.ErrCode);
    }

    public async Task<GatewayResult> RefundAsync(string transactionRef, decimal amount, CancellationToken cancellationToken = default)
    {
        var response = await _client.SendAsync(
            new LiqPayRequest("refund", ToKopecks(amount), Currency, transactionRef, "Refund", transactionRef),
            cancellationToken);

        return response.Status == "reversed"
            ? new GatewayResult(true, response.PaymentId, null)
            : new GatewayResult(false, null, response.ErrDescription ?? response.ErrCode);
    }

    private static long ToKopecks(decimal amount) => (long)Math.Round(amount * 100, MidpointRounding.AwayFromZero);
}
