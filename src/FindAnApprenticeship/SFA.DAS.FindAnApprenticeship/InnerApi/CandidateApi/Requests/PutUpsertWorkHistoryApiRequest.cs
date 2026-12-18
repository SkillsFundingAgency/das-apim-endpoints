using System;
using SFA.DAS.FindAnApprenticeship.Domain.Models;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests
{
    public class PutUpsertWorkHistoryApiRequest(
        Guid applicationId,
        Guid candidateId,
        Guid id,
        PutUpsertWorkHistoryApiRequest.PutUpsertWorkHistoryApiRequestData data)
        : IPutApiRequest
    {
        public string PutUrl => $"api/candidates/{candidateId}/applications/{applicationId}/work-history/{id}";
        public object Data { get; set; } = data;

        public class PutUpsertWorkHistoryApiRequestData
        {
            public WorkHistoryType WorkHistoryType { get; set; }
            public string Employer { get; set; }
            public string JobTitle { get; set; }
            public string Description { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime? EndDate { get; set; }
        }
    }
}
