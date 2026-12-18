using SFA.DAS.Apim.Shared.Interfaces;
using System;
using SFA.DAS.FindAnApprenticeship.Domain.Models;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests
{
    public class GetWorkHistoriesApiRequest(Guid applicationId, Guid candidateId, WorkHistoryType workHistoryType)
        : IGetApiRequest
    {
        public string GetUrl => $"api/candidates/{candidateId}/applications/{applicationId}/work-history?workHistoryType={workHistoryType}";
    }
}
