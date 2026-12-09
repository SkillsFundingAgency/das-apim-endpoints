using MediatR;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.FindAnApprenticeship.Domain;
using SFA.DAS.FindAnApprenticeship.Domain.EmailTemplates;
using SFA.DAS.FindAnApprenticeship.Domain.Models;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Responses;
using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Responses;
using SFA.DAS.FindAnApprenticeship.Interfaces;
using SFA.DAS.Notifications.Messages.Commands;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using ApplicationReviewStatus = SFA.DAS.Recruit.Contracts.ApiResponses.ApplicationReviewStatus;
using IRecruitApiClient = SFA.DAS.Recruit.Contracts.Client.IRecruitApiClient<SFA.DAS.Recruit.Contracts.Client.RecruitApiConfiguration>;

namespace SFA.DAS.FindAnApprenticeship.Application.Commands.Apply.SubmitApplication;

public class SubmitApplicationCommandHandler(IRecruitApiClient recruitApiClient, 
    ICandidateApiClient<CandidateApiConfiguration> candidateApiClient,
    IVacancyService vacancyService,
    INotificationService notificationService,
    IMetrics metrics,
    EmailEnvironmentHelper helper,
    ILogger<SubmitApplicationCommandHandler> logger)
    : IRequestHandler<SubmitApplicationCommand>
{
    public async Task Handle(SubmitApplicationCommand request, CancellationToken cancellationToken)
    {
        var application = await GetApplicationAsync(request);
        if (application is null) return;

        var vacancy = await GetVacancyAsync(application);
        if (vacancy is null) return;

        await CreateApplicationReviewAsync(application, vacancy);

        await Task.WhenAll(
            SendCandidateConfirmationEmailAsync(application, vacancy),
            MarkApplicationSubmittedAsync(request.ApplicationId, request.CandidateId));

        if (vacancy.VacancySource == VacancyDataSource.Raa)
            metrics.IncreaseVacancySubmitted(application.VacancyReference);

        await SendRecruitNotificationsAsync(request.ApplicationId);
    }

    // Fetch Application
    private async Task<GetApplicationApiResponse?> GetApplicationAsync(SubmitApplicationCommand request)
    {
        var app = await candidateApiClient.Get<GetApplicationApiResponse>(
            new GetApplicationApiRequest(request.CandidateId, request.ApplicationId, true));

        if (app is null || app.Status == ApplicationStatus.Submitted)
            return null;

        return app;
    }

    // Fetch Vacancy
    private async Task<GetApprenticeshipVacancyItemResponse?> GetVacancyAsync(GetApplicationApiResponse application)
    {
        var vacancy = await vacancyService.GetVacancy(application.VacancyReference);
        return vacancy as GetApprenticeshipVacancyItemResponse;
    }

    // Create application review in Recruit
    private async Task CreateApplicationReviewAsync(GetApplicationApiResponse app, GetApprenticeshipVacancyItemResponse vacancy)
    {
        int.TryParse(vacancy.Ukprn, out var ukprn);

        var response = await recruitApiClient.PutWithResponseCode<NullResponse>(
            new PutApplicationreviewsByApplicationIdApiRequest
            {
                ApplicationId = app.Id,
                Data = new PutApplicationReviewRequest
                {
                    AccountId = vacancy.AccountId.GetValueOrDefault(),
                    AccountLegalEntityId = vacancy.AccountLegalEntityId.GetValueOrDefault(),
                    ApplicationId = app.Id,
                    CandidateId = app.CandidateId,
                    Ukprn = ukprn,
                    VacancyReference = vacancy.VacancyReference.ConvertVacancyReferenceToLong(),
                    VacancyTitle = vacancy.Title,
                    AdditionalQuestion1 = vacancy.AdditionalQuestion1,
                    AdditionalQuestion2 = vacancy.AdditionalQuestion2,
                    SubmittedDate = DateTime.UtcNow,
                    Status = ApplicationReviewStatus.New
                }
            });

        if (!response.StatusCode.IsSuccessStatusCode())
        {
            logger.LogError("Failed to create application review in Recruit v2 for app '{Id}' - {Error}",
                app.Id, response.ErrorContent);
            throw new ApplicationException($"Failed to create application review in Recruit v2 for app '{app.Id}'");
        }
    }

    // Send candidate confirmation email
    private async Task SendCandidateConfirmationEmailAsync(GetApplicationApiResponse app, GetApprenticeshipVacancyItemResponse vacancy)
    {
        var email = new SubmitApplicationEmail(
            Constants.EmailTemplate.SubmitApplicationEmailTemplateId,
            app.Candidate.Email,
            app.Candidate.FirstName,
            vacancy.Title,
            vacancy.EmployerName,
            vacancyService.GetVacancyWorkLocation(vacancy, true),
            helper.CandidateApplicationUrl);

        await notificationService.Send(new SendEmailCommand(email.TemplateId, email.RecipientAddress, email.Tokens));
    }

    // Update application status
    private async Task MarkApplicationSubmittedAsync(Guid applicationId, Guid candidateId)
    {
        var patch = new JsonPatchDocument<Domain.Models.Application>();
        patch.Replace(x => x.Status, ApplicationStatus.Submitted);

        var patchApplicationApiRequest = new PatchApplicationApiRequest(applicationId, candidateId, patch);
        
        var patchApplicationPolicy = PatchApplicationPolicy(applicationId);

        var result = await patchApplicationPolicy.ExecuteAsync(() => candidateApiClient.PatchWithResponseCode(patchApplicationApiRequest));
        if (!result.StatusCode.IsSuccessStatusCode())
        {
            logger.LogError("Failed to update application status for app '{Id}' - {Error}", applicationId, result.ErrorContent);
            throw new ApplicationException($"Failed to update application status for app '{applicationId}'");
        }
    }

    // Send Recruit notification emails
    private async Task SendRecruitNotificationsAsync(Guid applicationId)
    {
        var response = await recruitApiClient.PostWithResponseCode<List<NotificationEmail>>(
            new PostApplicationreviewsByIdCreateNotificationsApiRequest
            {
                Id = applicationId
            });

        if (!response.StatusCode.IsSuccessStatusCode())
        {
            logger.LogError("Failed to create application review notifications for app '{Id}' - {Error}",
                applicationId, response.ErrorContent);
            return;
        }

        var sendEmailTasks = response.Body
            .Select(x => notificationService.Send(
                new SendEmailCommand(x.TemplateId.ToString(), x.RecipientAddress, x.Tokens as IReadOnlyDictionary<string, string>)))
            .ToArray();

        await Task.WhenAll(sendEmailTasks);
    }
    
    
    private AsyncRetryPolicy<ApiResponse<string>> PatchApplicationPolicy(Guid applicationId)
    {
        return Policy
            .HandleResult<ApiResponse<string>>(r => r.StatusCode != HttpStatusCode.OK)
            .WaitAndRetryAsync(3, _ => TimeSpan.FromMilliseconds(200), 
                (response, _, retryCount, _) =>
                {
                    logger.LogInformation("SubmitApplicationCommandHandler: Unable to update {ApplicationId}. Retry {RetryCount} due to {StatusCode} response", applicationId, retryCount, response.Result.StatusCode);
                });
    }
}