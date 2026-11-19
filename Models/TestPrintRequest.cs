using System.ComponentModel.DataAnnotations;

namespace SaaSLocalBridge.Models;

public class TestPrintRequest
{
    [Required]
    public string PrinterName { get; set; } = string.Empty;
}
