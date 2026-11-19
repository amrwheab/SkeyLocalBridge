using Microsoft.AspNetCore.Mvc;
using SaaSLocalBridge.Models;
using SaaSLocalBridge.Services;
using SaaSLocalBridge.Services.EcrPaymentServices;

namespace SaaSLocalBridge.Controllers;

[ApiController]
[Route("api/payments/ecr")]
public class EcrPaymentController : ControllerBase
{
    private readonly IEcrPaymentService _ecrPaymentService;

    public EcrPaymentController(IEcrPaymentService ecrPaymentService)
    {
        _ecrPaymentService = ecrPaymentService;
    }

    [HttpPost("Pay")]
    public async Task<IActionResult> Pay([FromBody] EcrPaymentRequest request, CancellationToken cancellationToken)
    {
        var result = await _ecrPaymentService.PayAsync(request, cancellationToken);

        if (!string.IsNullOrWhiteSpace(result.ErrorMessage) || result.Resault == "Faild")
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    [HttpGet("read/{transactionId}")]
    public async Task<IActionResult> ReadFileOnly(
        string transactionId,
        CancellationToken cancellationToken)
    {
        var dirPath = @"C:\ecr";
        var filePath = Path.Combine(dirPath, transactionId);

        if (!System.IO.File.Exists(filePath))
        {
            return NotFound(new
            {
                success = false,
                transactionId,
                filePath,
                message = $"File not found: {filePath}"
            });
        }

        var content = await System.IO.File.ReadAllTextAsync(
            filePath,
            cancellationToken);

        return Ok(new
        {
            success = true,
            transactionId,
            filePath,
            content
        });
    }
}