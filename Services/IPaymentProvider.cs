using SaaSLocalBridge.Models;

namespace SaaSLocalBridge.Services;

public interface IPaymentProvider
{
    string Name { get; }

    Task<PaymentResult> ProcessAsync(PaymentRequest request, CancellationToken cancellationToken = default);
}
