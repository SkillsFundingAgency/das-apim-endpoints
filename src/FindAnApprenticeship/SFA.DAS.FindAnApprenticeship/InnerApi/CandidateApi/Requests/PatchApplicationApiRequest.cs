using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using SFA.DAS.Apim.Shared.Interfaces;
using System;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests
{
    public class PatchApplicationApiRequest(
        Guid applicationId,
        Guid candidateId,
        JsonPatchDocument<Domain.Models.Application> data)
        : IPatchApiRequest<JsonPatchDocument<Domain.Models.Application>>
    {
        public JsonPatchDocument<Domain.Models.Application> Data { get; set; } = data;

        public string PatchUrl => $"api/Candidates/{candidateId}/applications/{applicationId}";
    }
}
