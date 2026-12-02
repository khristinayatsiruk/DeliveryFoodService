using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace FoodDelivery.Infrastructure.Payments;

public sealed record LiqPayRequest(string Action, long AmountInKopecks, string Currency, string OrderId, string Description, string? PaymentId = null);

public sealed record LiqPayResponse(string Status, string? PaymentId, string? ErrCode, string? ErrDescription);

public sealed class FakeLiqPayOptions
{
    public const string SectionName = "PaymentGateway";

    public decimal DeclineAmountAbove { get; init; } = 5000m;
}

public sealed class FakeLiqPayClient
{
    private readonly ConcurrentDictionary<string, long> _payments = new();
    private readonly FakeLiqPayOptions _options;

    public FakeLiqPayClient(IOptions<FakeLiqPayOptions> options)
    {
        _options = options.Value;
    }

    public Task<LiqPayResponse> SendAsync(LiqPayRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(request.Action switch
        {
            "pay" => Pay(request),
            "refund" => Refund(request),
            _ => new LiqPayResponse("error", null, "unknown_action", $"Action '{request.Action}' is not supported.")
        });

    private LiqPayResponse Pay(LiqPayRequest request)
    {
        if (request.AmountInKopecks <= 0)
        {
            return new LiqPayResponse("failure", null, "invalid_amount", "Amount must be positive.");
        }

        if (request.AmountInKopecks > (long)(_options.DeclineAmountAbove * 100))
        {
            return new LiqPayResponse("failure", null, "limit_exceeded", "Card limit exceeded.");
        }

        var paymentId = $"lp_{Guid.NewGuid():N}";
        _payments[paymentId] = request.AmountInKopecks;
        return new LiqPayResponse("success", paymentId, null, null);
    }

    private LiqPayResponse Refund(LiqPayRequest request)
    {
        if (request.PaymentId is null || !_payments.TryRemove(request.PaymentId, out _))
        {
            return new LiqPayResponse("failure", request.PaymentId, "payment_not_found", "Payment not found.");
        }

        return new LiqPayResponse("reversed", request.PaymentId, null, null);
    }
}
