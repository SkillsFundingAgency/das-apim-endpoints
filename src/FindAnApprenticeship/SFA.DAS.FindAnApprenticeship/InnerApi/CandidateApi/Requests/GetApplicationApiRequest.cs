using System;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests
{
    public class GetApplicationApiRequest(Guid candidateId, Guid applicationId, bool includeDetail) : IGetApiRequest
    {
        public string GetUrl => $"api/candidates/{candidateId}/applications/{applicationId}?includeDetail={includeDetail}";
    }
}
