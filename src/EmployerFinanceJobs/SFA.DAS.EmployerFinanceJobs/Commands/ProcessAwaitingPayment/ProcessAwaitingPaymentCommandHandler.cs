using System.Collections.Concurrent;
using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.EmployerFinanceJobs.Commands.ProcessAwaitingPayment;

public class ProcessAwaitingPaymentCommandHandler(
    ILogger<ProcessAwaitingPaymentCommandHandler> logger,
    IFundingProjectionApiClient<FundingProjectionApiConfiguration> fundingProjectionApiClient,
    IFinanceApiClient<FinanceApiConfiguration> financeApiClient)
    : IRequestHandler<ProcessAwaitingPaymentCommand, ImportLearnersBatchResult>
{
    public async Task<ImportLearnersBatchResult> Handle(ProcessAwaitingPaymentCommand request, CancellationToken cancellationToken)
    {
        var failedApprenticeshipIds = new ConcurrentBag<long>();

        await Parallel.ForEachAsync(
            request.Summaries,
            new ParallelOptions { MaxDegreeOfParallelism = ImportLearnersRules.MaxDegreeOfParallelism, CancellationToken = cancellationToken },
            async (summary, _) =>
            {
                try
                {
                    var payments = await financeApiClient.Get<List<GetApprenticeshipPaymentByAccountIdResponse>>(
                        new GetApprenticeshipPaymentByAccountIdRequest(request.AccountId, summary.ApprenticeshipId));
                    await PutPeriodEndPaymentSummary(request, summary, payments);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to update period end payment for apprenticeship {Id}", summary.ApprenticeshipId);
                    failedApprenticeshipIds.Add(summary.ApprenticeshipId);
                }
            });

        return new ImportLearnersBatchResult
        {
            RecordsProcessed = request.Summaries.Count,
            FailedRecordsCount = failedApprenticeshipIds.Count,
            FailedApprenticeshipIds = [.. failedApprenticeshipIds]
        };
    }

    private async Task PutPeriodEndPaymentSummary(
        ProcessAwaitingPaymentCommand request,
        ApprenticeshipPaymentSummaryResponse summary,
        List<GetApprenticeshipPaymentByAccountIdResponse>? apprenticeshipPayments)
    {
        var paymentDetails = ImportLearnersRules.GetPaymentDetails(
            apprenticeshipPayments, summary.StartDate, summary.EndDate, summary.TotalCost, request.PaymentDate);

        // Only the payments have changed, so everything else is put back as it was
        var putRequest = new PutApprenticeshipPaymentSummaryRequest(request.AccountId, summary.ApprenticeshipId, new PutApprenticeshipPaymentSummaryRequestData
        {
            Dob = summary.Dob ?? default,
            StartDate = summary.StartDate,
            EndDate = summary.EndDate,
            IsTransfer = summary.IsTransfer,
            Status = summary.Status,
            TotalCost = summary.TotalCost,
            TotalPaid = paymentDetails.TotalPaid,
            Uln = summary.Uln,
            LastPaymentAmount = paymentDetails.LastPaymentAmount,
            LastPaymentDate = paymentDetails.LastPaymentDate,
            LastUpdatedDate = DateTime.UtcNow,
            ProviderId = summary.ProviderId,
            ProviderOrder = summary.ProviderOrder ?? 0,
            LearningType = summary.LearningType,
            ApprovalDate = summary.ApprovalDate,
            FirstApprovalDate = summary.FirstApprovalDate,
        });

        var result = await fundingProjectionApiClient.PutWithResponseCode<ApprenticeshipPaymentSummaryResponse>(putRequest);

        result.EnsureSuccessStatusCode();
    }
}
