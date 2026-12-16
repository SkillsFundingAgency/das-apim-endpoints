using System;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.MsaBrokerage.InnerApi.Requests;

public class GetCandidateRequest(Guid candidateId) : IGetApiRequest
{
    public Guid CandidateId { get; } = candidateId;

    public string GetUrl => $"api/candidates/{CandidateId}";
}
