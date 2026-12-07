using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Events;

namespace SFA.DAS.Recruit.Handlers;

public class SharedApplicationReviewedEventHandler(
    ILogger<SharedApplicationReviewedEventHandler> logger,
    IRecruitApiClient apiClient) : INotificationHandler<SharedApplicationReviewedEvent>
{
    public async Task Handle(SharedApplicationReviewedEvent @event, CancellationToken cancellationToken)
    {
        var response = await apiClient.PostWithResponseCode<List<NotificationEmail>>(
            new PostApplicationreviewsByIdCreateNotificationsApiRequest { Id = @event.ApplicationReviewId});

        if (!response.StatusCode.IsSuccessStatusCode())
        {
            logger.LogError("Failed to create notifications for application review id '{ApplicationReviewId}' with error '{ErrorContent}'", @event.ApplicationReviewId, response.ErrorContent);
        }
    }
}