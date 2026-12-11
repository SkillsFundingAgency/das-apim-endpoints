using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.SharedOuterApi.Types.InnerApi.Requests.Recruit;

namespace SFA.DAS.Recruit.Api.Controllers;

[ApiController]
[Route("[controller]/")]
public class ReferenceDataController: ControllerBase
{
    [HttpGet]
    [Route("candidate-skills")]
    [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
    public async Task<IResult> GetCandidateSkills([FromServices] IRecruitApiClient apiClient)
    {
        var results = await apiClient.Get<List<string>>(new GetReferencedataCandidateSkillsApiRequest());
        return TypedResults.Ok(results);
    }

    [HttpGet]
    [Route("candidate-qualifications")]
    [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
    public async Task<IResult> GetCandidateQualifications([FromServices] IRecruitApiClient apiClient)
    {
        var results = await apiClient.Get<List<string>>(new GetReferencedataCandidateQualificationsApiRequest());
        return TypedResults.Ok(results);
    }
}