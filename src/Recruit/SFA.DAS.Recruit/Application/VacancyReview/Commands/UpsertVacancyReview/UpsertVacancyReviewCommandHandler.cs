using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Notifications.Messages.Commands;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.GraphQL;
using SFA.DAS.Recruit.GraphQL.RecruitInner.Mappers;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using StrawberryShake;

namespace SFA.DAS.Recruit.Application.VacancyReview.Commands.UpsertVacancyReview;

public class UpsertVacancyReviewCommandHandler(
    ILogger<UpsertVacancyReviewCommandHandler> logger,
    IRecruitApiClient<RecruitApiConfiguration> apiClient,
    IRecruitGqlClient recruitGqlClient,
    INotificationService notificationService) : IRequestHandler<UpsertVacancyReviewCommand>
{
    public async Task Handle(UpsertVacancyReviewCommand command, CancellationToken cancellationToken)
    {
        var request = new PutVacancyreviewsByIdApiRequest
        {
            Id = command.Id,
            Data = new PutVacancyReviewRequest
            {
                AccountId = command.VacancyReview.AccountId,
                AccountLegalEntityId = command.VacancyReview.AccountLegalEntityId,
                AutomatedQaOutcome = command.VacancyReview.AutomatedQaOutcome,
                AutomatedQaOutcomeIndicators = command.VacancyReview.AutomatedQaOutcomeIndicators,
                ClosedDate = command.VacancyReview.ClosedDate,
                CreatedDate = command.VacancyReview.CreatedDate,
                DismissedAutomatedQaOutcomeIndicators = command.VacancyReview.DismissedAutomatedQaOutcomeIndicators,
                ManualOutcome = command.VacancyReview.ManualOutcome,
                ManualQaComment = command.VacancyReview.ManualQaComment,
                ManualQaEditFieldIndicators = command.VacancyReview.ManualQaEditFieldIndicators,
                ManualQaFieldIndicators = command.VacancyReview.ManualQaFieldIndicators,
                OwnerType = command.VacancyReview.OwnerType,
                ReviewedByUserEmail = command.VacancyReview.ReviewedByUserEmail,
                ReviewedDate = command.VacancyReview.ReviewedDate,
                SlaDeadLine = command.VacancyReview.SlaDeadLine,
                Status = command.VacancyReview.Status,
                SubmissionCount = command.VacancyReview.SubmissionCount,
                SubmittedByUserEmail = command.VacancyReview.SubmittedByUserEmail,
                SubmittedByUserId = command.VacancyReview.SubmittedByUserEmail,
                Ukprn = command.VacancyReview.Ukprn,
                UpdatedFieldIdentifiers = command.VacancyReview.UpdatedFieldIdentifiers,
                VacancyReference = command.VacancyReview.VacancyReference,
                VacancySnapshot = command.VacancyReview.VacancySnapshot,
                VacancyTitle = command.VacancyReview.VacancyTitle,
            }
        };
        await apiClient.PutWithResponseCode<NullResponse>(request);

        if (command.VacancyReview.Status == ReviewStatus.New)
        {
            var vacancyResponse = await recruitGqlClient.GetVacancyByReference.ExecuteAsync(Convert.ToInt64(command.VacancyReview.VacancyReference), cancellationToken);
            if (vacancyResponse.IsErrorResult())
            {
                logger.LogError("Failed to create notifications for vacancy reference '{VacancyReferece}' with error '{ErrorContent}'",
                    command.VacancyReview.VacancyReference,
                    vacancyResponse.FormatErrors());
                return;
            }
            
            var vacancyId = vacancyResponse.Data!.Vacancies[0].Id;
            var response = await apiClient.PostWithResponseCode<List<NotificationEmail>>(new PostVacanciesByIdCreateNotificationsApiRequest { Id = vacancyId });
            if (!response.StatusCode.IsSuccessStatusCode())
            {
                logger.LogError("Failed to create notifications for vacancy id '{Id}' with error '{ErrorContent}'", vacancyId, response.ErrorContent);
                return;
            }

            var sendEmailTasks = response.Body
                .Select(x => notificationService.Send(new SendEmailCommand(x.TemplateId.ToString(), x.RecipientAddress, x.Tokens.ToDictionary())))
                .ToList();
            await Task.WhenAll(sendEmailTasks);
        }
    }
}