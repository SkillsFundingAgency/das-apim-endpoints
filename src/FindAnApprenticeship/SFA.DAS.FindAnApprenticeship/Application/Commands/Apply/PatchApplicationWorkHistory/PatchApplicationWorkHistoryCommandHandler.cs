using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.Application.Commands.Apply.PatchApplicationWorkHistory
{
    public class PatchApplicationWorkHistoryCommandHandler(
        ICandidateApiClient<CandidateApiConfiguration> candidateApiClient,
        ILogger<PatchApplicationWorkHistoryCommandHandler> logger)
        : IRequestHandler<PatchApplicationWorkHistoryCommand, PatchApplicationWorkHistoryCommandResponse>
    {
        public async Task<PatchApplicationWorkHistoryCommandResponse> Handle(PatchApplicationWorkHistoryCommand request, CancellationToken cancellationToken)
        {
            var jsonPatchDocument = new JsonPatchDocument<Domain.Models.Application>();
            if (request.WorkExperienceStatus > 0)
            {
                //jsonPatchDocument.Replace(x => x.WorkExperienceStatus, request.WorkExperienceStatus);
                jsonPatchDocument.Replace(x => x.JobsStatus, request.WorkExperienceStatus);
            }

            var patchRequest = new PatchApplicationApiRequest(request.ApplicationId, request.CandidateId, jsonPatchDocument);
            var response = await candidateApiClient.PatchWithResponseCode(patchRequest);
            if (response.StatusCode == System.Net.HttpStatusCode.OK)
                return new PatchApplicationWorkHistoryCommandResponse
                {
                    Application = JsonConvert.DeserializeObject<Domain.Models.Application>(response.Body)
                };

            logger.LogError($"Unable to patch application for candidate Id {request.CandidateId}");
            throw new HttpRequestContentException($"Unable to patch application for candidate Id {request.CandidateId}", response.StatusCode, response.ErrorContent);
        }
    }
}
