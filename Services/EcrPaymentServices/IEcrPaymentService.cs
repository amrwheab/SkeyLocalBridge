using SaaSLocalBridge.Models;

namespace SaaSLocalBridge.Services.EcrPaymentServices
{
    public interface IEcrPaymentService
    {
        Task<EcrPaymentResponse> PayAsync(EcrPaymentRequest request, CancellationToken cancellationToken);
    }
}
