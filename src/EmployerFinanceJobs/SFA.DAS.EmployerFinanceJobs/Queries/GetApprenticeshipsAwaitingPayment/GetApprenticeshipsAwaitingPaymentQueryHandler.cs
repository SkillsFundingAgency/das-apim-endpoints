using MediatR;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.EmployerFinanceJobs.Queries.GetApprenticeshipsAwaitingPayment;

public class GetApprenticeshipsAwaitingPaymentQueryHandler(
    IFundingProjectionApiClient<FundingProjectionApiConfiguration> fundingProjectionApiClient)
    : IRequestHandler<GetApprenticeshipsAwaitingPaymentQuery, List<ApprenticeshipPaymentSummaryResponse>>
{
    public async Task<List<ApprenticeshipPaymentSummaryResponse>> Handle(GetApprenticeshipsAwaitingPaymentQuery request, CancellationToken cancellationToken) =>
        await fundingProjectionApiClient.Get<List<ApprenticeshipPaymentSummaryResponse>>(
            new GetApprenticeshipPaymentSummariesRequest(request.AccountId, request.PaymentDate)) ?? [];
}
