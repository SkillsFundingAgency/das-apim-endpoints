using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;

public sealed record GetFirstApprovedApprenticeshipRequest(long AccountId, long ProviderId) : IGetApiRequest
{
    public string GetUrl =>
        $"api/apprenticeships?accountId={AccountId}&providerId={ProviderId}&sortField=AgreedOn&reverseSort=True&pageNumber=1&pageItemCount=1";
}
