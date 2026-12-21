using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;

using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.Application.Commands.Apply.UpdateAdditionalQuestion;
public class UpdateAdditionalQuestionCommandHandler(
    ICandidateApiClient<CandidateApiConfiguration> apiClient,
    ILogger<UpdateAdditionalQuestionCommandHandler> logger)
    : IRequestHandler<UpdateAdditionalQuestionCommand, UpdateAdditionalQuestionQueryResult>
{
    public async Task<UpdateAdditionalQuestionQueryResult> Handle(UpdateAdditionalQuestionCommand command, CancellationToken cancellationToken)
    {
        var jsonPatchDocument = new JsonPatchDocument<Domain.Models.Application>();

        switch (command.UpdatedAdditionalQuestion)
        {
            case 1:
                jsonPatchDocument.Replace(x => x.AdditionalQuestion1Status, command.AdditionalQuestionSectionStatus);
                break;

            case 2:
                jsonPatchDocument.Replace(x => x.AdditionalQuestion2Status, command.AdditionalQuestionSectionStatus);
                break;

            default:
                break;
        }

        var patchRequest = new PatchApplicationApiRequest(command.ApplicationId, command.CandidateId, jsonPatchDocument);
        var patchResult = await apiClient.PatchWithResponseCode(patchRequest);
        if (patchResult.StatusCode != System.Net.HttpStatusCode.OK)
        {
            logger.LogError($"Unable to patch application for candidate Id {command.CandidateId}");
            throw new HttpRequestContentException($"Unable to patch application for candidate Id {command.CandidateId}", patchResult.StatusCode, patchResult.ErrorContent);
        }

        var requestBody = new PutUpsertAdditionalQuestionApiRequest.PutUpsertAdditionalQuestionApiRequestData
        {
            Answer = command.Answer
        };
        var request = new PutUpsertAdditionalQuestionApiRequest(command.ApplicationId, command.CandidateId, command.Id, requestBody);

        var upsertResult = await apiClient.PutWithResponseCode<PutUpsertAdditionalQuestionApiResponse>(request);
        upsertResult.EnsureSuccessStatusCode();

        if (upsertResult is null) return null;

        return new UpdateAdditionalQuestionQueryResult
        {
            Application = JsonConvert.DeserializeObject<Domain.Models.Application>(patchResult.Body),
            Id = upsertResult.Body.Id
        };
    }
}
