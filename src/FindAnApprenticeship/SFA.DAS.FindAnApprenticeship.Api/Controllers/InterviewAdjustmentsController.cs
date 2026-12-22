using System;
using System.Net;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SFA.DAS.FindAnApprenticeship.Api.Models.Applications;
using SFA.DAS.FindAnApprenticeship.Application.Commands.Apply.CreateInterviewAdjustments;
using SFA.DAS.FindAnApprenticeship.Application.Queries.Apply.GetInterviewAdjustments;

namespace SFA.DAS.FindAnApprenticeship.Api.Controllers;

[ApiController]
[Route("applications/{applicationId:guid}/[controller]")]
public class InterviewAdjustmentsController(IMediator mediator, ILogger<InterviewAdjustmentsController> logger)
    : Controller
{
    [HttpGet]
    public async Task<IActionResult> Get([FromRoute] Guid applicationId, [FromQuery] Guid candidateId)
    {
        try
        {
            var result = await mediator.Send(new GetInterviewAdjustmentsQuery
            {
                ApplicationId = applicationId,
                CandidateId = candidateId
            });

            if (result is null) return NotFound();

            return Ok((GetInterviewAdjustmentsApiResponse)result);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Get Interview Adjustments : An error occurred");
            return new StatusCodeResult((int)HttpStatusCode.InternalServerError);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Post([FromRoute] Guid applicationId, [FromBody] PostInterviewAdjustmentsApiRequest request)
    {
        try
        {
            var result = await mediator.Send(new UpsertInterviewAdjustmentsCommand
            {
                ApplicationId = applicationId,
                CandidateId = request.CandidateId,
                InterviewAdjustmentsDescription = request.InterviewAdjustmentsDescription,
                InterviewAdjustmentsSectionStatus = request.InterviewAdjustmentsSectionStatus
            });

            if (result == null)
            {
                return NotFound();
            }

            return Created($"{result.Id}", result.Application);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error posting interview adjustments for application {applicationId}", applicationId);
            return new StatusCodeResult((int)HttpStatusCode.InternalServerError);
        }
    }
}
