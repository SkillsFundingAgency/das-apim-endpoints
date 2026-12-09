using System;
using SFA.DAS.FindAnApprenticeship.Domain.Models;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;

public class GetApplicationsApiRequest(Guid candidateId, ApplicationStatus? status = null) : IGetApiRequest
{
    public string GetUrl => status.HasValue
            ? $"api/candidates/{candidateId}/applications?status={status}"
            : $"api/candidates/{candidateId}/applications";
}