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
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicant;
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicantAddresses;
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicantApplications;
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicants;
using SFA.DAS.MsaBrokerage.Configuration;

namespace SFA.DAS.MsaBrokerage.Api.Controllers;

[ApiController]
[Route(ApplicantLinks.ApplicantsPath)]
public class ApplicantsController(
    IMediator mediator,
    MsaBrokerageConfiguration configuration,
    ILogger<ApplicantsController> logger) : ControllerBase
{
    [HttpGet("")]
    [ProducesResponseType(typeof(GetApplicantsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetApplicants(
        [FromQuery] int page = 1,
        [FromQuery] int? pageSize = null,
        [FromQuery] DateTime? addedFrom = null)
    {
        var size = PagingValidator.Validate(ModelState, configuration, page, pageSize);

        if (!ModelState.IsValid)
        {
            return BadRequest(new ValidationProblemDetails(ModelState));
        }

        try
        {
            var result = await mediator.Send(new GetApplicantsQuery
            {
                AddedFromDate = addedFrom,
                PageNumber = page,
                PageSize = size
            });

            return Ok(GetApplicantsResponse.From(result ?? new GetApplicantsQueryResult { PageNumber = page, PageSize = size }));
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error attempting to get applicants");
            return ServerError("Error attempting to get applicants");
        }
    }

    [HttpGet("{applicantId}")]
    [ProducesResponseType(typeof(ApplicantResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetApplicant([FromRoute] string applicantId)
    {
        if (!TryGetApplicantId(applicantId, out var id))
        {
            return BadRequest(new ValidationProblemDetails(ModelState));
        }

        try
        {
            var result = await mediator.Send(new GetApplicantQuery { ApplicantId = id });

            if (result?.Applicant == null)
            {
                return NotFound();
            }

            return Ok(ApplicantResponse.From(result.Applicant));
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error attempting to get applicant {ApplicantId}", id);
            return ServerError("Error attempting to get applicant");
        }
    }

    [HttpGet("{applicantId}/addresses")]
    [ProducesResponseType(typeof(List<AddressResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetApplicantAddresses([FromRoute] string applicantId)
    {
        if (!TryGetApplicantId(applicantId, out var id))
        {
            return BadRequest(new ValidationProblemDetails(ModelState));
        }

        try
        {
            var result = await mediator.Send(new GetApplicantAddressesQuery { ApplicantId = id });

            if (result == null || result.Addresses.Count == 0)
            {
                return NotFound();
            }

            return Ok(result.Addresses.Select(address => (AddressResponse)address).ToList());
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error attempting to get addresses for applicant {ApplicantId}", id);
            return ServerError("Error attempting to get applicant addresses");
        }
    }

    [HttpGet("{applicantId}/applications")]
    [ProducesResponseType(typeof(List<ApplicationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetApplicantApplications([FromRoute] string applicantId)
    {
        if (!TryGetApplicantId(applicantId, out var id))
        {
            return BadRequest(new ValidationProblemDetails(ModelState));
        }

        try
        {
            var result = await mediator.Send(new GetApplicantApplicationsQuery { ApplicantId = id });

            if (result == null || result.Applications.Count == 0)
            {
                return NotFound();
            }

            return Ok(result.Applications.Select(application => (ApplicationResponse)application).ToList());
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error attempting to get applications for applicant {ApplicantId}", id);
            return ServerError("Error attempting to get applicant applications");
        }
    }

    private bool TryGetApplicantId(string applicantId, out Guid id)
    {
        if (Guid.TryParse(applicantId, out id))
        {
            return true;
        }

        ModelState.AddModelError(nameof(applicantId), "applicantId must be a valid identifier");
        return false;
    }

    private ObjectResult ServerError(string description)
    {
        return new ObjectResult(new ErrorResponse { Code = (int)HttpStatusCode.InternalServerError, Description = description })
        {
            StatusCode = (int)HttpStatusCode.InternalServerError
        };
    }
}
