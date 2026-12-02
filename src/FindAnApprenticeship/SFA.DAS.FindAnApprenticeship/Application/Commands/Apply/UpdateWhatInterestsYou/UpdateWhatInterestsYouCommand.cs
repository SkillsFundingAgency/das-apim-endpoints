using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.Extensions.Logging;
using SFA.DAS.FindAnApprenticeship.Domain.Models;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;

using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.Application.Commands.Apply.UpdateWhatInterestsYou
{
    public class UpdateWhatInterestsYouCommand : IRequest
    {
        public Guid ApplicationId { get; set; }
        public Guid CandidateId { get; set; }
        public string AnswerText { get; set; }
        public bool IsComplete { get; set; }
    }

    public class UpdateWhatInterestsYouCommandHandler(
        ICandidateApiClient<CandidateApiConfiguration> candidateApiClient,
        ILogger<UpdateWhatInterestsYouCommandHandler> logger)
        : IRequestHandler<UpdateWhatInterestsYouCommand>
    {
        public async Task Handle(UpdateWhatInterestsYouCommand request, CancellationToken cancellationToken)
        {
            var jsonPatchDocument = new JsonPatchDocument<Domain.Models.Application>();
            jsonPatchDocument.Replace(x => x.InterestsStatus, request.IsComplete ? SectionStatus.Completed : SectionStatus.InProgress);
            jsonPatchDocument.Replace(x => x.WhatIsYourInterest, request.AnswerText);

            var patchRequest = new PatchApplicationApiRequest(request.ApplicationId, request.CandidateId, jsonPatchDocument);
            var response = await candidateApiClient.PatchWithResponseCode(patchRequest);
            
            if (response.StatusCode == System.Net.HttpStatusCode.OK) return;

            logger.LogError($"Unable to patch application for candidate Id {request.CandidateId}");
            throw new HttpRequestContentException(
                $"Unable to patch application for candidate Id {request.CandidateId}", response.StatusCode,
                response.ErrorContent);
        }
    }
}
