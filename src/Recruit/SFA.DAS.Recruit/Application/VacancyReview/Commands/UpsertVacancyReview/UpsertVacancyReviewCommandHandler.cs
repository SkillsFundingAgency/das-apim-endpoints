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
using SFA.DAS.Recruit.InnerApi.Recruit.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using ReviewStatus = SFA.DAS.SharedOuterApi.Types.Domain.Recruit.ReviewStatus;

namespace SFA.DAS.Recruit.Application.VacancyReview.Commands.UpsertVacancyReview;

public class UpsertVacancyReviewCommandHandler(
    ILogger<UpsertVacancyReviewCommandHandler> logger,
    IRecruitApiClient<RecruitApiConfiguration> apiClient,
    INotificationService notificationService) : IRequestHandler<UpsertVacancyReviewCommand>
{
    public async Task Handle(UpsertVacancyReviewCommand request, CancellationToken cancellationToken)
    {
        await apiClient.PutWithResponseCode<NullResponse>(new PutCreateVacancyReviewRequest(request.Id, request.VacancyReview));

        if (request.VacancyReview.Status == ReviewStatus.New)
        {
            var response = await apiClient.PostWithResponseCode<List<NotificationEmail>>(new PostVacanciesByIdCreateNotificationsApiRequest { Id = request.VacancyReview.VacancyId });
            if (!response.StatusCode.IsSuccessStatusCode())
            {
                logger.LogError("Failed to create notifications for vacancy id '{Id}' with error '{ErrorContent}'", request.VacancyReview.VacancyId, response.ErrorContent);
                return;
            }

            var sendEmailTasks = response.Body
                .Select(x => notificationService.Send(new SendEmailCommand(x.TemplateId.ToString(), x.RecipientAddress, x.Tokens.ToDictionary())))
                .ToList();
            await Task.WhenAll(sendEmailTasks);
        }
    }
}