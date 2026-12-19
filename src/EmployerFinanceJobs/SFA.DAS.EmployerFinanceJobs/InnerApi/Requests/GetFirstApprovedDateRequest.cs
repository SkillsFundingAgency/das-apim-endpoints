using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;

public sealed record GetFirstApprovedDateRequest(long AccountId, long ProviderId) : IGetApiRequest
{
    public string GetUrl => $"api/apprenticeships/first-approved-date?accountId={AccountId}&providerId={ProviderId}";
}
