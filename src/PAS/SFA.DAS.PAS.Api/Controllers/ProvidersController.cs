using Microsoft.AspNetCore.Mvc;

namespace SFA.DAS.PAS.Api.Controllers;

[Route("[controller]")]
[ApiController]
public class ProvidersController : ControllerBase
{
    [HttpGet]
    [Route("{ukprn:int}")]
    public async Task<IActionResult> GetProviderFromRegister(int ukprn)
    {
        return Ok(new List<string> { "Provider1", "Provider2", "Provider3" });
    }
}
