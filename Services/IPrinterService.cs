using SaaSLocalBridge.Models;

namespace SaaSLocalBridge.Services;

public interface IPrinterService
{
    IReadOnlyList<PrinterDto> GetInstalledPrinters();
}
