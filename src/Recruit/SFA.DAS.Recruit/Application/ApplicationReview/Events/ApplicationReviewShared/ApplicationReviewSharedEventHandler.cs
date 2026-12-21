using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Notifications.Messages.Commands;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Domain;
using SFA.DAS.Recruit.Domain.Constants;
using SFA.DAS.Recruit.Domain.EmailTemplates;
using SFA.DAS.SharedOuterApi.Types.Models.Messages;
using RecruitUser = SFA.DAS.Recruit.Contracts.ApiResponses.RecruitUser;

namespace SFA.DAS.Recruit.Application.ApplicationReview.Events.ApplicationReviewShared;

// <summary>
// Handles the command to share an application review via email.
// </summary>
public class ApplicationReviewSharedEventHandler(
    IRecruitApiClient apiClient,
    INotificationService notificationService,
    EmailEnvironmentHelper helper) : INotificationHandler<ApplicationReviewSharedEvent>
{
    public async Task Handle(ApplicationReviewSharedEvent request, CancellationToken cancellationToken)
    {
        var employerReviewUrl = string.Format(helper.ApplicationReviewSharedEmployerUrl, request.HashAccountId, request.VacancyId.ToString(), request.ApplicationId.ToString());
        var users = await apiClient.Get<List<RecruitUser>>(new GetUserByEmployeraccountidByEmployerAccountIdApiRequest(request.AccountId, NotificationTypes.ApplicationSharedWithEmployer));

        var usersToNotify = users.Where(user => user.NotificationPreferences.EventPreferences.Any(c =>
            c.Frequency.Equals(NotificationFrequency.Immediately))).ToList();

        var emailTasks = usersToNotify
            .Select(x => ApplicationReviewSharedEmailTemplate(request, x, employerReviewUrl))
            .Select(email => new SendEmailCommand(email.TemplateId, email.RecipientAddress, email.Tokens))
            .Select(notificationService.Send).ToList();

        await Task.WhenAll(emailTasks);
    }

    private EmailTemplateArguments ApplicationReviewSharedEmailTemplate(ApplicationReviewSharedEvent request, RecruitUser apiResponse, string employerReviewUrl) =>
        new ApplicationReviewSharedEmailTemplate(EmailTemplate.ApplicationReviewSharedEmailTemplatedId.ToString(),
            apiResponse.Email,
            apiResponse.Name?.Split(' ')[0],
            request.TrainingProvider,
            request.AdvertTitle,
            request.VacancyReference.ToString(),
            employerReviewUrl);
}