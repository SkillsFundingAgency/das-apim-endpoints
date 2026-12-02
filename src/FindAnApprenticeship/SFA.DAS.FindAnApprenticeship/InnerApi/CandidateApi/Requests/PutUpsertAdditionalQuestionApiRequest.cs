using System;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
public class PutUpsertAdditionalQuestionApiRequest(
    Guid applicationId,
    Guid candidateId,
    Guid id,
    PutUpsertAdditionalQuestionApiRequest.PutUpsertAdditionalQuestionApiRequestData data)
    : IPutApiRequest
{
    public string PutUrl => $"api/candidates/{candidateId}/applications/{applicationId}/additional-question/{id}";
    public object Data { get; set; } = data;

    public class PutUpsertAdditionalQuestionApiRequestData
    {
        public string Answer { get; set; }
    }
}
