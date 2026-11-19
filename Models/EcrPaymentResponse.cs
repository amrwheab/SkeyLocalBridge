namespace SaaSLocalBridge.Models;

public class EcrPaymentResponse
{
    public string? Resault { get; set; }

    public string TransactionId { get; set; } = default!;

    public string? Command { get; set; }

    public string? FilePath { get; set; }

    public string? FileContent { get; set; }

    public string? ErrorMessage { get; set; }
}