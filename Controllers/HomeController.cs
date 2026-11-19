using Microsoft.AspNetCore.Mvc;

namespace SaaSLocalBridge.Controllers;

[ApiController]
public class HomeController : ControllerBase
{
    [HttpGet("/")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult Get() =>
        Ok(new { service = "SaaS Local Bridge", version = "1.0" });
}
