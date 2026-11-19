using Microsoft.AspNetCore.Mvc;
using SaaSLocalBridge.Models;
using SaaSLocalBridge.Services;

namespace SaaSLocalBridge.Controllers;

[ApiController]
[Route("Printer")]
[Route("api/[controller]")]
public class PrinterController : ControllerBase
{
    private readonly IPrinterService _printerService;

    public PrinterController(IPrinterService printerService) => _printerService = printerService;

    /// <summary>Lists installed printers on this machine.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PrinterDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<PrinterDto>> GetPrinters() =>
        Ok(_printerService.GetInstalledPrinters());
}
