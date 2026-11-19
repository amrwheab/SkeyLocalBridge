namespace SaaSLocalBridge.Models;

public class PaymentResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? TransactionId { get; set; }
    public string Provider { get; set; } = string.Empty;
}
