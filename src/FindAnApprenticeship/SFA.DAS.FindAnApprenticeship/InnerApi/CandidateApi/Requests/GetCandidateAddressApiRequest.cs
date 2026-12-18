using SFA.DAS.Apim.Shared.Interfaces;
using System;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
public class GetCandidateAddressApiRequest(Guid candidateId) : IGetApiRequest
{
    public string GetUrl =>
        $"api/candidates/{candidateId}/addresses";
}
