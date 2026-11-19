using SaaSLocalBridge.Models;

namespace SaaSLocalBridge.Services;

/// <summary>
/// Simulates a local Fawry-capable device / POS interaction. Replace with real SDK or serial/USB protocol as needed.
/// </summary>
public class FawryPaymentProvider : IPaymentProvider
{
    public string Name => "fawry";

    public async Task<PaymentResult> ProcessAsync(PaymentRequest request, CancellationToken cancellationToken = default)
    {
        await Task.Delay(50, cancellationToken);
        var id = $"FAWRY-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}";
        return new PaymentResult
        {
            Success = true,
            Message = "Simulated Fawry device session completed (integrate real device here).",
            TransactionId = id,
            Provider = Name
        };
    }
}
