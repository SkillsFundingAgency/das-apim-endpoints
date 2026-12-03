using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Notifications.Messages.Commands;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Events;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.Handlers;

public class VacancySubmittedEventHandler(
    ILogger<VacancySubmittedEventHandler> logger,
    IRecruitApiClient<RecruitApiConfiguration> apiClient,
    INotificationService notificationService): INotificationHandler<VacancySubmittedEvent>
{
    public async Task Handle(VacancySubmittedEvent @event, CancellationToken cancellationToken)
    {
        var response = await apiClient.PostWithResponseCode<List<NotificationEmail>>(new PostVacanciesByIdCreateNotificationsApiRequest { Id = @event.VacancyId });
        if (!response.StatusCode.IsSuccessStatusCode())
        {
            logger.LogError("Failed to create notifications for vacancy id '{VacancyId}' with error '{ErrorContent}'", @event.VacancyId, response.ErrorContent);
            return;
        }

        var sendEmailTasks = response.Body
            .Select(x => notificationService.Send(new SendEmailCommand(x.TemplateId.ToString(), x.RecipientAddress, x.Tokens.ToDictionary())))
            .ToList();
        await Task.WhenAll(sendEmailTasks);
    }
}