using MediatR;
using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.EmployerFinanceJobs.Queries.GetImportLearnersContext;

public class GetImportLearnersContextQueryHandler(
    ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration> commitmentsV2ApiClient,
    IFinanceApiClient<FinanceApiConfiguration> financeApiClient)
    : IRequestHandler<GetImportLearnersContextQuery, GetImportLearnersContextResult>
{
    public async Task<GetImportLearnersContextResult> Handle(GetImportLearnersContextQuery request, CancellationToken cancellationToken)
    {
        var periodEndsTask = financeApiClient.Get<List<GetPeriodEndResponse>>(new GetPeriodEndsRequest());
        var providerPaymentsPriorityTask = commitmentsV2ApiClient.Get<GetProviderPaymentsPriorityResponse>(
            new GetProviderPaymentsPriorityRequest(request.AccountId));

        await Task.WhenAll(periodEndsTask, providerPaymentsPriorityTask);

        return new GetImportLearnersContextResult
        {
            PeriodEndPaymentDate = ImportLearnersRules.GetLatestPeriodEndPaymentDate(periodEndsTask.Result),
            ProviderPaymentPriorities = (providerPaymentsPriorityTask.Result?.ProviderPaymentPriorities ?? [])
                .Select(p => new ProviderPaymentPriority(p.ProviderId, p.PriorityOrder))
                .ToList()
        };
    }
}
