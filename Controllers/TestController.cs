using Microsoft.AspNetCore.Mvc;

namespace RateLimiter.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { message = "ok" });
}
