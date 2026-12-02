#nullable enable
using System;
using SFA.DAS.FindAnApprenticeship.Domain.Models;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
public class PutUpsertAboutYouItemApiRequest(
    Guid candidateId,
    PutUpsertAboutYouItemApiRequest.PutUpdateAboutYouItemApiRequestData data)
    : IPutApiRequest
{
    public string PutUrl => $"api/candidates/{candidateId}/about-you";
    public object Data { get; set; } = data;

    public class PutUpdateAboutYouItemApiRequestData
    {
        public GenderIdentity? Sex { get; set; }
        public EthnicGroup? EthnicGroup { get; set; }
        public EthnicSubGroup? EthnicSubGroup { get; set; }
        public string? IsGenderIdentifySameSexAtBirth { get; set; }
        public string? OtherEthnicSubGroupAnswer { get; set; }
    }
}
