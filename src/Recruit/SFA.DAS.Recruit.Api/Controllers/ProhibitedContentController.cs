using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.InnerApi.Requests;

namespace SFA.DAS.Recruit.Api.Controllers;

[ApiController]
[Route("[controller]/")]
public class ProhibitedContentController(ILogger<ProhibitedContentController> logger): ControllerBase
{
    [HttpGet]
    [Route("profanities")]
    public async Task<IActionResult> GetProfanities([FromServices] IRecruitApiClient recruitInnerClient)
    {
        var response = await recruitInnerClient.GetWithResponseCode<List<string>>(new GetProhibitedcontentByContentTypeApiRequest(ProhibitedContentType.Profanity));
        if (response.StatusCode.IsSuccessStatusCode())
        {
            return Ok(response.Body);
        }

        logger.LogError("Failed to retrieve profanities list, response had status '{Status}' with content '{ErrorContent}'", response.StatusCode, response.ErrorContent);
        return Ok(new List<string>());
    }
    
    [HttpGet]
    [Route("bannedPhrases")]
    public async Task<IActionResult> GetBannedPhrases([FromServices] IRecruitApiClient recruitInnerClient)
    {
        var response = await recruitInnerClient.GetWithResponseCode<List<string>>(new GetProhibitedcontentByContentTypeApiRequest(ProhibitedContentType.BannedPhrases));
        if (response.StatusCode.IsSuccessStatusCode())
        {
            return Ok(response.Body);
        }

        logger.LogError("Failed to retrieve banned phrases, response had status '{Status}' with content '{ErrorContent}'", response.StatusCode, response.ErrorContent);
        return Ok(new List<string>());
    }
}