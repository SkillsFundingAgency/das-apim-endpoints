using System;
using SFA.DAS.FindAnApprenticeship.Domain.Models;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests
{
    public class GetWorkHistoryItemApiRequest(
        Guid applicationId,
        Guid candidateId,
        Guid workHistoryItemId,
        WorkHistoryType workHistoryType)
        : IGetApiRequest
    {
        public string GetUrl => $"api/candidates/{candidateId}/applications/{applicationId}/work-history/{workHistoryItemId}?workHistoryType={workHistoryType}";
    }
}
