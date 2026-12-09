using MediatR;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.FindAnApprenticeship.Domain.EmailTemplates;
using SFA.DAS.FindAnApprenticeship.Domain.Models;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Responses;
using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Responses;
using SFA.DAS.FindAnApprenticeship.InnerApi.RecruitApi.Responses;
using SFA.DAS.FindAnApprenticeship.Interfaces;
using SFA.DAS.Notifications.Messages.Commands;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using ApplicationReview = SFA.DAS.Recruit.Contracts.ApiResponses.ApplicationReview;
using IRecruitApiClient = SFA.DAS.Recruit.Contracts.Client.IRecruitApiClient<SFA.DAS.Recruit.Contracts.Client.RecruitApiConfiguration>;
using SFA.DAS.FindAnApprenticeship.Domain;

namespace SFA.DAS.FindAnApprenticeship.Application.Commands.Apply.WithdrawApplication;

public class WithdrawApplicationCommandHandler(
    ICandidateApiClient<CandidateApiConfiguration> candidateApiClient, 
    IRecruitApiClient recruitApiClient,
    INotificationService notificationService,
    IVacancyService vacancyService,
    EmailEnvironmentHelper emailEnvironmentHelper) : IRequestHandler<WithdrawApplicationCommand>
{
    public async Task Handle(WithdrawApplicationCommand request, CancellationToken cancellationToken)
    {
        var application = await candidateApiClient.Get<GetApplicationApiResponse>(
            new GetApplicationApiRequest(request.CandidateId, request.ApplicationId, true));

        if (application is not { Status: ApplicationStatus.Submitted })
        {
            return;
        }

        //need to get the application from recruit v2 for the Id. 
        var applicationReview =
            await recruitApiClient.GetWithResponseCode<GetApplicationReviewResponse>(
                new GetApplicationreviewsApiRequest(request.ApplicationId));

        var patchTask = Task.FromResult(new ApiResponse<string>("", HttpStatusCode.Accepted, ""));

        if (applicationReview.StatusCode == HttpStatusCode.OK)
        {
            var jsonPatchApplicationReviewDocument = new JsonPatchDocument<ApplicationReview>();
            jsonPatchApplicationReviewDocument.Replace(x => x.WithdrawnDate, DateTime.UtcNow);
            var patchApplicationReviewApiRequest = new PatchApplicationreviewsByApplicationIdApiRequest
            {
                ApplicationId = applicationReview.Body.Id,
                Data = jsonPatchApplicationReviewDocument
            };

            patchTask = recruitApiClient.PatchWithResponseCode(patchApplicationReviewApiRequest);
        }
        

        var jsonPatchDocument = new JsonPatchDocument<Domain.Models.Application>();
        jsonPatchDocument.Replace(x => x.Status, ApplicationStatus.Withdrawn);
        var patchRequest = new PatchApplicationApiRequest(request.ApplicationId, request.CandidateId, jsonPatchDocument);

        var vacancy = await vacancyService.GetVacancy(application.VacancyReference);
        var withDrawnApplicationEmail = vacancy is GetApprenticeshipVacancyItemResponse apprenticeshipVacancy
            ? GetWithdrawApplicationEmail(application, apprenticeshipVacancy)
            : GetWithdrawApplicationEmail(application, await vacancyService.GetClosedVacancy(application.VacancyReference) as GetClosedVacancyResponse);

        await Task.WhenAll(
            candidateApiClient.PatchWithResponseCode(patchRequest),
            notificationService.Send(new SendEmailCommand(withDrawnApplicationEmail.TemplateId, withDrawnApplicationEmail.RecipientAddress, withDrawnApplicationEmail.Tokens)),
            patchTask
        );
    }

    private WithdrawApplicationEmail GetWithdrawApplicationEmail(GetApplicationApiResponse application, GetClosedVacancyResponse vacancyResponse)
    {
        return new WithdrawApplicationEmail(
            Constants.EmailTemplate.WithdrawApplicationEmailTemplateId,
            application.Candidate.Email,
            application.Candidate.FirstName,
            vacancyResponse.Title,
            vacancyResponse.EmployerName,
            vacancyService.GetVacancyWorkLocation(vacancyResponse, true));
    }

    private WithdrawApplicationEmail GetWithdrawApplicationEmail(GetApplicationApiResponse application, GetApprenticeshipVacancyItemResponse vacancyResponse)
    {
        return new WithdrawApplicationEmail(
            Constants.EmailTemplate.WithdrawApplicationEmailTemplateId,
            application.Candidate.Email,
            application.Candidate.FirstName,
            vacancyResponse.Title,
            vacancyResponse.EmployerName,
            vacancyService.GetVacancyWorkLocation(vacancyResponse, true));
    }
}