using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Notifications.Messages.Commands;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Domain;
using SFA.DAS.Recruit.Domain.EmailTemplates;
using SFA.DAS.Recruit.InnerApi.Recruit.Responses;
using SFA.DAS.Recruit.InnerApi.Requests;
using SFA.DAS.Recruit.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using ApplicationStatus = SFA.DAS.Recruit.Enums.ApplicationStatus;

namespace SFA.DAS.Recruit.Application.Candidates.Commands.CandidateApplicationStatus;

public class CandidateApplicationStatusCommandHandler(
    ICandidateApiClient<CandidateApiConfiguration> candidateApiClient,
    IRecruitApiClient<RecruitApiConfiguration> recruitApiClient,
    INotificationService notificationService,
    EmailEnvironmentHelper emailEnvironmentHelper)
    : IRequestHandler<CandidateApplicationStatusCommand, Unit>
{
    public async Task<Unit> Handle(CandidateApplicationStatusCommand request, CancellationToken cancellationToken)
    {
        ApiResponse<GetCandidateApiResponse> candidate = null;
        if (request.ApplicationId == Guid.Empty)
        {
            candidate =
                await candidateApiClient.GetWithResponseCode<GetCandidateApiResponse>(new GetCandidateByMigratedCandidateIdApiRequest(request.CandidateId));
            if (candidate.StatusCode == HttpStatusCode.NotFound)
            {
                return new Unit();
            }
            var applicationRequest =
                new GetApplicationByReferenceApiRequest(candidate.Body.Id, request.VacancyReference);
            var application = await
                candidateApiClient.GetWithResponseCode<GetApplicationByReferenceApiResponse>(applicationRequest);
            request.ApplicationId = application.Body.Id;
            request.CandidateId = application.Body.CandidateId;
        }

        candidate ??=
            await candidateApiClient.GetWithResponseCode<GetCandidateApiResponse>(
                new GetCandidateByIdApiRequest(request.CandidateId));
        
        var jsonPatchDocument = new JsonPatchDocument<InnerApi.Requests.Application>();
        var applicationStatus = request.Outcome.Equals("Successful", StringComparison.CurrentCultureIgnoreCase)
            ? ApplicationStatus.Successful
            : ApplicationStatus.UnSuccessful;
        jsonPatchDocument.Replace(x => x.ResponseNotes, request.Feedback);
        jsonPatchDocument.Replace(x => x.Status, applicationStatus);
        var patchRequest = new PatchApplicationApiRequest(request.ApplicationId, request.CandidateId, jsonPatchDocument);

        var applicationReviewStatus = applicationStatus switch
        {
            ApplicationStatus.Successful => ApplicationReviewStatus.Successful,
            _ => ApplicationReviewStatus.Unsuccessful
        };
        var jsonPatchApplicationReviewDocument = new JsonPatchDocument<Contracts.ApiResponses.ApplicationReview>();
        jsonPatchApplicationReviewDocument.Replace(x => x.CandidateFeedback, request.Feedback);
        jsonPatchApplicationReviewDocument.Replace(x => x.Status, applicationReviewStatus);
        jsonPatchApplicationReviewDocument.Replace(x => x.StatusUpdatedDate, DateTime.UtcNow);
        var patchApplicationReviewApiRequest = new PatchApplicationreviewsByApplicationIdApiRequest
        {
            ApplicationId = request.ApplicationId,
            Data = jsonPatchApplicationReviewDocument
        };
        
        SendEmailCommand sendEmailCommand;
        if (applicationStatus == ApplicationStatus.Successful)
        {
            var email = new ApplicationResponseSuccessEmailTemplate(
                emailEnvironmentHelper.SuccessfulApplicationEmailTemplateId, 
                candidate.Body.Email,
                candidate.Body.FirstName, request.VacancyTitle, request.VacancyEmployerName,
                GetLocation(request.VacancyLocation));
            sendEmailCommand = new SendEmailCommand(email.TemplateId, email.RecipientAddress, email.Tokens);
        }
        else
        {
            var unsuccessfulEmail = new ApplicationResponseUnsuccessfulEmailTemplate(
                emailEnvironmentHelper.UnsuccessfulApplicationEmailTemplateId,
                candidate.Body.Email,
                candidate.Body.FirstName, request.VacancyTitle, request.VacancyEmployerName,
                GetLocation(request.VacancyLocation),
                request.Feedback, emailEnvironmentHelper.CandidateApplicationUrl);
            sendEmailCommand = new SendEmailCommand(unsuccessfulEmail.TemplateId, unsuccessfulEmail.RecipientAddress, unsuccessfulEmail.Tokens);
        }
        
        await Task.WhenAll(
            notificationService.Send(sendEmailCommand), 
            candidateApiClient.PatchWithResponseCode(patchRequest),
            recruitApiClient.PatchWithResponseCode(patchApplicationReviewApiRequest));
        return new Unit();
    }

    /// <summary>
    /// Gets the location of the vacancy from the request.
    /// If the VacancyLocation is not provided, it returns "Unknown".
    /// </summary>
    /// <param name="vacancyLocation"></param>
    /// <returns>The location of the vacancy or "Unknown" if not provided. This ensures that the email tokens always have a meaningful value, avoiding null or empty strings.</returns>
    private static string GetLocation(string vacancyLocation)
    {
        return !string.IsNullOrWhiteSpace(vacancyLocation) ? vacancyLocation : "Unknown";
    }
}