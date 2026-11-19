using SaaSLocalBridge.Models;

namespace SaaSLocalBridge.Services;

public class MockPaymentProvider : IPaymentProvider
{
    public string Name => "mock";

    public Task<PaymentResult> ProcessAsync(PaymentRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = $"MOCK-{Guid.NewGuid():N}"[..16];
        return Task.FromResult(new PaymentResult
        {
            Success = true,
            Message = "Simulated local payment (mock).",
            TransactionId = id,
            Provider = Name
        });
    }
}
