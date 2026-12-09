using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;

using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.Application.Commands.Apply.PatchApplicationTrainingCourses;
public class PatchApplicationTrainingCoursesCommandHandler(
    ICandidateApiClient<CandidateApiConfiguration> candidateApiClient,
    ILogger<PatchApplicationTrainingCoursesCommandHandler> logger)
    : IRequestHandler<PatchApplicationTrainingCoursesCommand, PatchApplicationTrainingCoursesCommandResponse>
{
    public async Task<PatchApplicationTrainingCoursesCommandResponse> Handle(PatchApplicationTrainingCoursesCommand request, CancellationToken cancellationToken)
    {
        var jsonPatchDocument = new JsonPatchDocument<Domain.Models.Application>();
        if (request.TrainingCoursesStatus > 0)
        {
            jsonPatchDocument.Replace(x => x.TrainingCoursesStatus, request.TrainingCoursesStatus);
        }

        var patchRequest = new PatchApplicationApiRequest(request.ApplicationId, request.CandidateId, jsonPatchDocument);
        var response = await candidateApiClient.PatchWithResponseCode(patchRequest);
        if (response.StatusCode == System.Net.HttpStatusCode.OK)
            return new PatchApplicationTrainingCoursesCommandResponse
            {
                Application = JsonConvert.DeserializeObject<Domain.Models.Application>(response.Body)
            };

        logger.LogError($"Unable to patch application for candidate Id {request.CandidateId}");
        throw new HttpRequestContentException($"Unable to patch application for candidate Id {request.CandidateId}", response.StatusCode, response.ErrorContent);
    }
}
