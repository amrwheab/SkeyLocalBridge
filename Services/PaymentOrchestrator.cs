using SaaSLocalBridge.Models;

namespace SaaSLocalBridge.Services;

public class PaymentOrchestrator
{
    private readonly IReadOnlyDictionary<string, IPaymentProvider> _providers;
    private readonly FileLogWriter _log;

    public PaymentOrchestrator(IEnumerable<IPaymentProvider> providers, FileLogWriter log)
    {
        _providers = providers.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
        _log = log;
    }

    public async Task<PaymentResult> ProcessAsync(PaymentRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Provider))
            return new PaymentResult { Success = false, Message = "provider is required." };

        if (!_providers.TryGetValue(request.Provider.Trim(), out var provider))
            return new PaymentResult
            {
                Success = false,
                Message = $"Unknown provider '{request.Provider}'. Available: {string.Join(", ", _providers.Keys)}."
            };

        if (request.Amount <= 0)
            return new PaymentResult { Success = false, Message = "amount must be greater than zero." };

        try
        {
            var result = await provider.ProcessAsync(request, cancellationToken);
            _log.Write("Payment", $"OK provider={result.Provider} amount={request.Amount} tx={result.TransactionId}");
            return result;
        }
        catch (Exception ex)
        {
            _log.Write("Payment", "Failed", ex);
            return new PaymentResult { Success = false, Message = ex.Message, Provider = request.Provider };
        }
    }
}
