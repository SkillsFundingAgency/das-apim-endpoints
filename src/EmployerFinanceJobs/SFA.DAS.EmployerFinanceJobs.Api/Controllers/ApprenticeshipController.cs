using MediatR;
using Microsoft.AspNetCore.Mvc;
using SFA.DAS.EmployerFinanceJobs.Api.Models.Requests;
using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;
using SFA.DAS.EmployerFinanceJobs.Commands.ProcessApprenticeships;
using SFA.DAS.EmployerFinanceJobs.Commands.ProcessAwaitingPayment;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.EmployerFinanceJobs.Queries.GetApprenticeshipsAwaitingPayment;
using SFA.DAS.EmployerFinanceJobs.Queries.GetCommittedApprenticeships;
using SFA.DAS.EmployerFinanceJobs.Queries.GetImportLearnersContext;

namespace SFA.DAS.EmployerFinanceJobs.Api.Controllers;

[Route("api/[controller]/import-learners")]
[ApiController]
public class ApprenticeshipController(ILogger<ApprenticeshipController> logger,
    IMediator mediator) : ControllerBase
{
    [HttpGet("context")]
    [ProducesResponseType(typeof(GetImportLearnersContextResult), 200)]
    public async Task<IResult> GetImportLearnersContext([FromQuery] long accountId)
    {
        var result = await mediator.Send(new GetImportLearnersContextQuery(accountId));

        return TypedResults.Ok(result);
    }

    [HttpGet("apprenticeships")]
    [ProducesResponseType(typeof(GetCommittedApprenticeshipsResult), 200)]
    public async Task<IResult> GetCommittedApprenticeships(
        [FromQuery] long accountId,
        [FromQuery] bool isTransferOut,
        [FromQuery] DateTime? lastSuccessfulImportDate,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize)
    {
        var result = await mediator.Send(new GetCommittedApprenticeshipsQuery(
            accountId, isTransferOut, lastSuccessfulImportDate, pageNumber, pageSize));

        return TypedResults.Ok(result);
    }

    [HttpPost("apprenticeships/process")]
    [ProducesResponseType(typeof(ImportLearnersBatchResult), 200)]
    public async Task<IResult> ProcessApprenticeships([FromBody] PostProcessApprenticeshipsRequest request)
    {
        logger.LogInformation("Processing {Count} apprenticeships for account ID {AccountId}", request.Apprenticeships.Count, request.AccountId);

        var result = await mediator.Send(new ProcessApprenticeshipsCommand(
            request.AccountId, request.PeriodEndPaymentDate, request.ProviderPaymentPriorities, request.Apprenticeships));

        return TypedResults.Ok(result);
    }

    [HttpGet("awaiting-payment")]
    [ProducesResponseType(typeof(List<ApprenticeshipPaymentSummaryResponse>), 200)]
    public async Task<IResult> GetApprenticeshipsAwaitingPayment([FromQuery] long accountId, [FromQuery] DateOnly paymentDate)
    {
        var result = await mediator.Send(new GetApprenticeshipsAwaitingPaymentQuery(accountId, paymentDate));

        return TypedResults.Ok(result);
    }

    [HttpPost("awaiting-payment/process")]
    [ProducesResponseType(typeof(ImportLearnersBatchResult), 200)]
    public async Task<IResult> ProcessAwaitingPayment([FromBody] PostProcessAwaitingPaymentRequest request)
    {
        logger.LogInformation("Processing {Count} summaries awaiting payment for account ID {AccountId}", request.Summaries.Count, request.AccountId);

        var result = await mediator.Send(new ProcessAwaitingPaymentCommand(request.AccountId, request.PaymentDate, request.Summaries));

        return TypedResults.Ok(result);
    }
}
