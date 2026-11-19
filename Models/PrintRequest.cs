using System.Text.Json;

namespace SaaSLocalBridge.Models;

public class PrintRequest
{
    public string PrinterName { get; set; } = string.Empty;
    public string ReportName { get; set; } = string.Empty;
    public JsonElement? Data { get; set; }
    public PrintType PrintType { get; set; } = PrintType.Print;
}
