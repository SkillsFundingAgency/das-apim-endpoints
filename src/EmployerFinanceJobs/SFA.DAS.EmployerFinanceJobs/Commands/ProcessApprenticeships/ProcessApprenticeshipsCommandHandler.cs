using System.Collections.Concurrent;
using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;
using SFA.DAS.EmployerFinanceJobs.Domain.Enums;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.EmployerFinanceJobs.Commands.ProcessApprenticeships;

public class ProcessApprenticeshipsCommandHandler(
    ILogger<ProcessApprenticeshipsCommandHandler> logger,
    ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration> commitmentsV2ApiClient,
    IFundingProjectionApiClient<FundingProjectionApiConfiguration> fundingProjectionApiClient,
    IFinanceApiClient<FinanceApiConfiguration> financeApiClient,
    ICacheStorageService cacheStorageService)
    : IRequestHandler<ProcessApprenticeshipsCommand, ImportLearnersBatchResult>
{
    private const string FirstApprovedDateCacheKeyPrefix = "GetFirstApprovedDate_{0}_{1}";
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromDays(365); // Cache expiration set to 365 days for all cached data

    public async Task<ImportLearnersBatchResult> Handle(ProcessApprenticeshipsCommand request, CancellationToken cancellationToken)
    {
        var failedApprenticeshipIds = new ConcurrentBag<long>();

        await Parallel.ForEachAsync(
            request.Apprenticeships,
            new ParallelOptions { MaxDegreeOfParallelism = ImportLearnersRules.MaxDegreeOfParallelism, CancellationToken = cancellationToken },
            async (apprenticeship, _) =>
            {
                try
                {
                    var payments = await financeApiClient.Get<List<GetApprenticeshipPaymentByAccountIdResponse>>(
                        new GetApprenticeshipPaymentByAccountIdRequest(request.AccountId, apprenticeship.Id));
                    await PutApprenticeshipPaymentSummary(request, apprenticeship, payments);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to process apprenticeship {Id}", apprenticeship.Id);
                    failedApprenticeshipIds.Add(apprenticeship.Id);
                }
            });

        return new ImportLearnersBatchResult
        {
            RecordsProcessed = request.Apprenticeships.Count,
            FailedRecordsCount = failedApprenticeshipIds.Count,
            FailedApprenticeshipIds = [.. failedApprenticeshipIds]
        };
    }

    private async Task PutApprenticeshipPaymentSummary(
        ProcessApprenticeshipsCommand request,
        ImportLearnersApprenticeship apprenticeship,
        List<GetApprenticeshipPaymentByAccountIdResponse>? apprenticeshipPayments)
    {
        var paymentDetails = ImportLearnersRules.GetPaymentDetails(
            apprenticeshipPayments,
            DateOnly.FromDateTime(apprenticeship.StartDate),
            DateOnly.FromDateTime(apprenticeship.EndDate),
            apprenticeship.TotalAgreedPrice ?? 0,
            request.PeriodEndPaymentDate);

        var providerOrder = request.ProviderPaymentPriorities
            .FirstOrDefault(p => p.ProviderId == apprenticeship.ProviderId)?
            .PriorityOrder ?? 0;

        var firstApprovalDate = providerOrder == 0
            ? await GetFirstApprovalDateAsync(request.AccountId, apprenticeship.ProviderId)
            : null;

        var putRequest = new PutApprenticeshipPaymentSummaryRequest(request.AccountId, apprenticeship.Id, new PutApprenticeshipPaymentSummaryRequestData
        {
            Dob = DateOnly.FromDateTime(apprenticeship.DateOfBirth),
            StartDate = DateOnly.FromDateTime(apprenticeship.StartDate),
            EndDate = DateOnly.FromDateTime(apprenticeship.EndDate),
            IsTransfer = apprenticeship.IsTransfer,
            Status = apprenticeship.FreezedDate == null ? apprenticeship.ApprenticeshipStatus : ApprenticeshipStatus.Paused,
            TotalCost = apprenticeship.TotalAgreedPrice ?? 0,
            TotalPaid = paymentDetails.TotalPaid,
            Uln = long.Parse(apprenticeship.Uln),
            LastPaymentAmount = paymentDetails.LastPaymentAmount,
            LastPaymentDate = paymentDetails.LastPaymentDate,
            LastUpdatedDate = DateTime.UtcNow,
            ProviderId = apprenticeship.ProviderId,
            ProviderOrder = providerOrder,
            LearningType = apprenticeship.LearningType,
            ApprovalDate = apprenticeship.ApprovedOn,
            FirstApprovalDate = firstApprovalDate,
        });

        var result = await fundingProjectionApiClient.PutWithResponseCode<ApprenticeshipPaymentSummaryResponse>(putRequest);

        result.EnsureSuccessStatusCode();
    }

    private async Task<DateOnly?> GetFirstApprovalDateAsync(long accountId, long providerId)
    {
        var cacheKey = string.Format(FirstApprovedDateCacheKeyPrefix, accountId, providerId);

        var cached = await cacheStorageService.RetrieveFromCache<GetCommittedLearnersCostByAccountIdResponse>(cacheKey);
        var result = cached;

        if (result is null)
        {
            result = await commitmentsV2ApiClient.Get<GetCommittedLearnersCostByAccountIdResponse>(
                new GetCommittedLearnersCostByAccountIdRequest(accountId,
                    PageNumber: 1, PageItemCount: 1,
                    null,
                    null,
                    ProviderId: providerId,
                    SortField: "AgreedOn",
                    ReverseSort: true));

            if (result is not null)
                await cacheStorageService.SaveToCache(cacheKey, result, CacheExpiration);
        }

        var approvedOn = result?.Apprenticeships.FirstOrDefault()?.ApprovedOn;
        return approvedOn.HasValue ? DateOnly.FromDateTime(approvedOn.Value) : null;
    }
}
