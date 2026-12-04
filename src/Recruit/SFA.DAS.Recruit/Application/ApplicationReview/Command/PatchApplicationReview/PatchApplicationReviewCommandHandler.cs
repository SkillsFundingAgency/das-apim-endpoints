using MediatR;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using SFA.DAS.Recruit.InnerApi.Recruit.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Extensions;

namespace SFA.DAS.Recruit.Application.ApplicationReview.Command.PatchApplicationReview
{
    public class PatchApplicationReviewCommandHandler(
        IRecruitApiClient<RecruitApiConfiguration> recruitApiClient) : IRequestHandler<PatchApplicationReviewCommand>
    {
        public async Task Handle(PatchApplicationReviewCommand command, CancellationToken cancellationToken)
        {
            var jsonPatchApplicationReviewDocument = new JsonPatchDocument<Contracts.ApiResponses.ApplicationReview>();
            jsonPatchApplicationReviewDocument.Replace(x => x.HasEverBeenEmployerInterviewing, command.HasEverBeenEmployerInterviewing);
            jsonPatchApplicationReviewDocument.Replace(x => x.StatusUpdatedDate, DateTime.UtcNow);

            ApplicationReviewStatus? tempStatus = string.IsNullOrWhiteSpace(command.TemporaryReviewStatus)
                ? null
                : command.TemporaryReviewStatus.ToEnum<ApplicationReviewStatus>();
            jsonPatchApplicationReviewDocument.Replace(x => x.TemporaryReviewStatus, tempStatus);
            
            if (!string.IsNullOrEmpty(command.Status))
            {
                jsonPatchApplicationReviewDocument.Replace(x => x.Status, command.Status.ToEnum<ApplicationReviewStatus>());
            }
            if (!string.IsNullOrEmpty(command.EmployerFeedback))
            {
                jsonPatchApplicationReviewDocument.Replace(x => x.EmployerFeedback, command.EmployerFeedback);
            }
            if (!string.IsNullOrEmpty(command.CandidateFeedback))
            {
                jsonPatchApplicationReviewDocument.Replace(x => x.CandidateFeedback, command.CandidateFeedback);
            }
            if(command.DateSharedWithEmployer.HasValue)
            {
                jsonPatchApplicationReviewDocument.Replace(x => x.DateSharedWithEmployer, command.DateSharedWithEmployer.Value);
            }

            var patchApplicationReviewApiRequest = new PatchApplicationreviewsByApplicationIdApiRequest
            {
                ApplicationId = command.Id,
                Data = jsonPatchApplicationReviewDocument
            };
            var patchResponse = await recruitApiClient.PatchWithResponseCode(patchApplicationReviewApiRequest);
            if (patchResponse.StatusCode == HttpStatusCode.NotFound)
            {
                return;
            }

            patchResponse.EnsureSuccessStatusCode();
        }
    }
}
