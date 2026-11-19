using System.Text.Json;

namespace SaaSLocalBridge.Models;

public class PaymentRequest
{
    public string Provider { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public JsonElement? Metadata { get; set; }
}
