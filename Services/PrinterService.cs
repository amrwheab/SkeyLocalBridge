using System.Drawing.Printing;
using SaaSLocalBridge.Helpers;
using SaaSLocalBridge.Models;

namespace SaaSLocalBridge.Services;

public class PrinterService : IPrinterService
{
    public IReadOnlyList<PrinterDto> GetInstalledPrinters()
    {
        return WindowsPrintSession.Run(() =>
        {
            var defaultName = new PrinterSettings().PrinterName;
            var list = new List<PrinterDto>();
            foreach (string name in PrinterSettings.InstalledPrinters)
            {
                list.Add(new PrinterDto
                {
                    Name = name,
                    IsDefault = string.Equals(name, defaultName, StringComparison.OrdinalIgnoreCase)
                });
            }

            return (IReadOnlyList<PrinterDto>)list;
        });
    }
}
