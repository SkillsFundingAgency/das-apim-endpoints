using System;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
public class GetAdditionalQuestionApiRequest(Guid applicationId, Guid candidateId, Guid id) : IGetApiRequest
{
    public string GetUrl => $"api/candidates/{candidateId}/applications/{applicationId}/additional-question/{id}";
}
