using System.Text.Json.Serialization;

namespace SaaSLocalBridge.Models;

public class PrintResponse
{
    public bool Success { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Message { get; set; }
}
