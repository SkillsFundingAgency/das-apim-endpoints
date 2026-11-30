using System;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAll;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAllChangeHistoryEmployer;

namespace SFA.DAS.Approvals.Api.Controllers;

[ApiController]
[Route("change-history/")]
public class ChangeHistoryController(IMediator mediator, ILogger<ChangeHistoryController> logger) : ControllerBase
{
    [HttpGet]
    [Route("{apprenticeshipId:long}")]
    public async Task<IActionResult> GetChangeHistory(long apprenticeshipId)
    {
        try
        {
            var queryResult = await mediator.Send(new GetChangeHistoryQuery(apprenticeshipId));

            var model = queryResult;
            return Ok(model);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error attempting to get change history for apprenticeshipId: {ApprenticeshipId}", apprenticeshipId);
            return BadRequest();
        }
    }

    [HttpGet]
    [Route("/provider/{providerId}/apprentices/change-history")]
    public async Task<IActionResult> GetChangeHistoryForAllLearnersOfProvider(
        long providerId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50)
    {
        if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest();
        }

        try
        {
            var queryResult = await mediator.Send(new GetAllChangeHistoryForProviderQuery(providerId)
            {
                PageNumber = pageNumber,
                PageSize = pageSize
            });

            var model = queryResult;
            return Ok(model);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error attempting to get change history for ProviderId: {ProviderId}", providerId);
            return BadRequest();
        }
    }

    [HttpGet]    
    [Route("/employer/{accountId:long}/apprentices/change-history")]
    public async Task<IActionResult> GetChangeHistoryForEmployer(long accountId, [FromQuery] InnerApi.Requests.GetAllChangeHistoryForEmployerRequest request)
    {
        try
        {
            var queryResult = await mediator.Send(new GetAllChangeHistoryForEmployerQuery
            {
                AccountId = accountId,
                PageNumber = request.PageNumber,
                PageItemCount = request.PageItemCount,
                SortField = request.SortField,
                ReverseSort = request.ReverseSort,
                SearchTerm = request.SearchTerm,
                SelectedProvider = request.SelectedProvider,
                SelectedDecision = request.SelectedDecision
            });
            var model = queryResult;
            return Ok(model);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error attempting to get change history for Employer: {accountId}", accountId);
            return BadRequest();
        }
    }
}