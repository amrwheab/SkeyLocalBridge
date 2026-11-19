using SaaSLocalBridge.Models;

namespace SaaSLocalBridge.Services;

public interface IPrintService
{
    Task<PrintResponse> PrintReportAsync(PrintRequest request, CancellationToken cancellationToken = default);

    /// <summary>Exports the report to PDF in memory and sends it to the printer (no disk write).</summary>
    Task<PrintResponse> PrintPdfAsync(PrintRequest request, CancellationToken cancellationToken = default);

    Task<PrintResponse> PrintTestAsync(TestPrintRequest request, CancellationToken cancellationToken = default);
}
