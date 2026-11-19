using Microsoft.AspNetCore.Mvc;
using SaaSLocalBridge.Models;
using SaaSLocalBridge.Services;

namespace SaaSLocalBridge.Controllers;

[ApiController]
[Route("Payment")]
[Route("api/[controller]")]
public class PaymentController : ControllerBase
{
    private readonly PaymentOrchestrator _payments;

    public PaymentController(PaymentOrchestrator payments) => _payments = payments;

    [HttpPost]
    [ProducesResponseType(typeof(PaymentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(PaymentResult), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaymentResult>> PayAsync(
        [FromBody] PaymentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _payments.ProcessAsync(request, cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
