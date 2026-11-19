using Microsoft.AspNetCore.Mvc;
using SaaSLocalBridge.Models;
using SaaSLocalBridge.Services;

namespace SaaSLocalBridge.Controllers;

[ApiController]
[Route("Print")]
[Route("api/[controller]")]
public class PrintController : ControllerBase
{
    private readonly IPrintService _printService;

    public PrintController(IPrintService printService) => _printService = printService;

    /// <summary>Print a Stimulsoft report directly, or render to PDF in memory and send that PDF to the printer.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PrintResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(PrintResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PrintResponse>> PrintAsync(
        [FromBody] PrintRequest request,
        CancellationToken cancellationToken)
    {
        var result = request.PrintType == PrintType.Pdf
            ? await _printService.PrintPdfAsync(request, cancellationToken)
            : await _printService.PrintReportAsync(request, cancellationToken);

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Print a simple text test receipt (no Stimulsoft).</summary>
    [HttpPost("test")]
    [ProducesResponseType(typeof(PrintResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(PrintResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PrintResponse>> TestPrintAsync(
        [FromBody] TestPrintRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _printService.PrintTestAsync(request, cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
