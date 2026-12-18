using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SFA.DAS.MsaBrokerage.Api.Models;
using SFA.DAS.MsaBrokerage.Api.Validation;
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplications;
using SFA.DAS.MsaBrokerage.Configuration;

namespace SFA.DAS.MsaBrokerage.Api.Controllers;

[ApiController]
[Route("apprenticeship/applications")]
public class ApplicationsController(
    IMediator mediator,
    MsaBrokerageConfiguration configuration,
    ILogger<ApplicationsController> logger) : ControllerBase
{
    [HttpGet("")]
    [ProducesResponseType(typeof(List<ApplicationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetApplications(
        [FromQuery] int page = 1,
        [FromQuery] int? pageSize = null,
        [FromQuery] DateTime? appliedFromDate = null)
    {
        var size = PagingValidator.Validate(ModelState, configuration, page, pageSize);

        if (!ModelState.IsValid)
        {
            return BadRequest(new ValidationProblemDetails(ModelState));
        }

        try
        {
            var result = await mediator.Send(new GetApplicationsQuery
            {
                AddedFromDate = appliedFromDate,
                PageNumber = page,
                PageSize = size
            });

            return Ok((result?.Applications ?? new List<SFA.DAS.MsaBrokerage.Models.CandidateApplication>())
                .Select(application => (ApplicationResponse)application)
                .ToList());
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error attempting to get applications");
            return new ObjectResult(new ErrorResponse
            {
                Code = (int)HttpStatusCode.InternalServerError,
                Description = "Error attempting to get applications"
            })
            {
                StatusCode = (int)HttpStatusCode.InternalServerError
            };
        }
    }
}
