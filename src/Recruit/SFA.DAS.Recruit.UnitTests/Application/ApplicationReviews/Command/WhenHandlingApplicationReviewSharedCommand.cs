using System.Collections.Generic;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Notifications.Messages.Commands;
using SFA.DAS.Recruit.Application.ApplicationReview.Events.ApplicationReviewShared;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using EmailEnvironmentHelper = SFA.DAS.Recruit.Domain.EmailEnvironmentHelper;

namespace SFA.DAS.Recruit.UnitTests.Application.ApplicationReviews.Command;

[TestFixture]
internal class WhenHandlingApplicationReviewSharedCommand
{
    [Test, MoqAutoData]
    public async Task Then_If_The_Command_Is_Handled_Then_Notifications_Sent_For_Employers_With_Immediate_Notification(
        ApplicationReviewSharedEvent command,
        RecruitUser userApiResponse1,
        RecruitUser userApiResponse2,
        RecruitUser userApiResponse3,
        [Frozen] EmailEnvironmentHelper emailEnvironmentHelper,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        [Frozen] Mock<INotificationService> notificationService,
        ApplicationReviewSharedEventHandler handler)
    {
        userApiResponse1.Name = "firstName lastName";
        userApiResponse1.NotificationPreferences.EventPreferences =
        [
            new NotificationPreference
            {
                Event = NotificationTypes.VacancyApprovedOrRejected,
                Frequency = NotificationFrequency.Immediately,
                Method = "Email",
                Scope = NotificationScope.OrganisationVacancies
            }
        ];
        userApiResponse3.NotificationPreferences.EventPreferences =
        [
            new NotificationPreference
            {
                Event = NotificationTypes.VacancyApprovedOrRejected,
                Frequency = NotificationFrequency.Daily,
                Method = "Email",
                Scope = NotificationScope.OrganisationVacancies
            }
        ];
        
        recruitApiClient
            .Setup(x => x.Get<List<RecruitUser>>(It.Is<GetUserByEmployeraccountidByEmployerAccountIdApiRequest>(c => c.GetUrl.Contains(command.AccountId.ToString()))))
            .ReturnsAsync([userApiResponse1, userApiResponse2, userApiResponse3]);

        await handler.Handle(command, CancellationToken.None);

        var employerReviewUrl = string.Format(emailEnvironmentHelper.ApplicationReviewSharedEmployerUrl, command.HashAccountId, command.VacancyId.ToString(), command.ApplicationId.ToString());

        notificationService.Verify(x => x.Send(
            It.Is<SendEmailCommand>(c =>
                c.TemplateId == emailEnvironmentHelper.ApplicationReviewSharedEmailTemplatedId
                && c.RecipientsAddress == userApiResponse1.Email
                && c.Tokens["firstName"] == "firstName"
                && c.Tokens["trainingProvider"] == command.TrainingProvider
                && c.Tokens["advertTitle"] == command.AdvertTitle
                && c.Tokens["vacancyReference"] == command.VacancyReference.ToString()
                && c.Tokens["applicationURL"] == employerReviewUrl)
        ), Times.Once);

        notificationService.Verify(x => x.Send(It.IsAny<SendEmailCommand>()), Times.Once);
    }
}