using System.Net;
using System.Threading.Tasks;
using System;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SFA.DAS.FindAnApprenticeship.Api.Models.Applications;
using SFA.DAS.FindAnApprenticeship.Application.Queries.Apply.GetAdditionalQuestion;
using SFA.DAS.FindAnApprenticeship.Application.Commands.Apply.UpdateAdditionalQuestion;

namespace SFA.DAS.FindAnApprenticeship.Api.Controllers;

[ApiController]
[Route("applications/{applicationId}/[controller]")]
public class AdditionalQuestionsController(IMediator mediator, ILogger<AdditionalQuestionsController> logger)
    : Controller
{
    [HttpGet]
    public async Task<IActionResult> Get([FromRoute] Guid applicationId, [FromQuery] Guid candidateId, [FromQuery] Guid id, [FromQuery] int additionalQuestion)
    {
        try
        {
            var result = await mediator.Send(new GetAdditionalQuestionQuery
            {
                ApplicationId = applicationId,
                CandidateId = candidateId,
                Id = id,
                AdditionalQuestion = additionalQuestion
            });

            if (result is null) return NotFound();

            return Ok((GetAdditionalQuestionApiResponse)result);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Get Additional Question : An error occurred");
            return new StatusCodeResult((int)HttpStatusCode.InternalServerError);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Post([FromRoute] Guid applicationId, [FromBody] PostAdditionalQuestionApiRequest request)
    {
        try
        {
            var result = await mediator.Send(new UpdateAdditionalQuestionCommand
            {
                ApplicationId = applicationId,
                CandidateId = request.CandidateId,
                Id = request.Id,
                Answer = request.Answer,
                UpdatedAdditionalQuestion = request.UpdatedAdditionalQuestion,
               AdditionalQuestionSectionStatus = request.AdditionalQuestionSectionStatus
            });

            if (result is null) return NotFound();

            return Created($"{result.Id}", result.Application);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error posting additional question for application:{applicationId}", applicationId);
            return new StatusCodeResult((int)HttpStatusCode.InternalServerError);
        }
    }
}
