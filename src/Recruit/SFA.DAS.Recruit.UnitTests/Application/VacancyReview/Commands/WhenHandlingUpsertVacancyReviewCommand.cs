using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Microsoft.Extensions.Logging;
using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Notifications.Messages.Commands;
using SFA.DAS.Recruit.Application.VacancyReview.Commands.UpsertVacancyReview;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.GraphQL;
using SFA.DAS.Recruit.InnerApi.Recruit.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using StrawberryShake;

namespace SFA.DAS.Recruit.UnitTests.Application.VacancyReview.Commands;

public class WhenHandlingUpsertVacancyReviewCommand
{
    [Test, RecursiveMoqAutoData]
    public async Task Submitted_Vacancy_Sends_Immediate_Emails(
        Guid vacancyId,
        long vacancyReference,
        UpsertVacancyReviewCommand command,
        List<NotificationEmail> response,
        Mock<IGetVacancyByReference_Vacancies> vacancy,
        Mock<IOperationResult<IGetVacancyByReferenceResult>> queryResult,
        [Frozen] Mock<IRecruitGqlClient> recruitGqlClient,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> apiClient,
        [Frozen] Mock<INotificationService> notificationService,
        [Greedy] UpsertVacancyReviewCommandHandler sut)
    {
        // arrange
        command.VacancyReview.VacancyReference = vacancyReference.ToString();
        command.VacancyReview.Status = ReviewStatus.New;
        
        vacancy.Setup(x => x.Id).Returns(vacancyId);
        queryResult.Setup(x => x.Data).Returns(new GetVacancyByReferenceResult([vacancy.Object]));
        queryResult.Setup(x => x.Errors).Returns([]);
        recruitGqlClient
            .Setup(x => x.GetVacancyByReference.ExecuteAsync(vacancyReference, CancellationToken.None))
            .ReturnsAsync(queryResult.Object);
        
        List<SendEmailCommand> sentEmails = [];
        var expectedEmails = response.Select(x => new SendEmailCommand(x.TemplateId.ToString(), x.RecipientAddress, x.Tokens.ToDictionary()));

        apiClient
            .Setup(x => x.PutWithResponseCode<NullResponse>(It.IsAny<PutVacancyreviewsByIdApiRequest>()))
            .ReturnsAsync(new ApiResponse<NullResponse>(null!, HttpStatusCode.OK, null));
        
        PostVacanciesByIdCreateNotificationsApiRequest? capturedRequest = null;
        apiClient
            .Setup(x => x.PostWithResponseCode<List<NotificationEmail>>(It.IsAny<PostVacanciesByIdCreateNotificationsApiRequest>(), It.IsAny<bool>()))
            .Callback<IPostApiRequest, bool>((x, _) => capturedRequest = x as PostVacanciesByIdCreateNotificationsApiRequest)
            .ReturnsAsync(new ApiResponse<List<NotificationEmail>>(response, HttpStatusCode.OK, null));
        
        notificationService
            .Setup(x => x.Send(It.IsAny<SendEmailCommand>()))
            .Callback<SendEmailCommand>(sentEmails.Add);

        // act
        await sut.Handle(command, CancellationToken.None);

        // assert
        capturedRequest.Should().NotBeNull();
        capturedRequest.Id.Should().Be(vacancyId);
        capturedRequest.Data.Should().BeNull();
        notificationService.Verify(x => x.Send(It.IsAny<SendEmailCommand>()), Times.Exactly(response.Count));
        sentEmails.Should().BeEquivalentTo(expectedEmails);
    }
    
    [Test, RecursiveMoqAutoData]
    public async Task Then_If_Submitted_Emails_Does_Not_Return_Successfully_Then_No_Emails_Are_Sent(
        Guid vacancyId,
        long vacancyReference,
        UpsertVacancyReviewCommand command,
        Mock<IGetVacancyByReference_Vacancies> vacancy,
        Mock<IOperationResult<IGetVacancyByReferenceResult>> queryResult,
        [Frozen] Mock<IRecruitGqlClient> recruitGqlClient,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> apiClient,
        [Frozen] Mock<INotificationService> notificationService,
        [Frozen] Mock<ILogger<UpsertVacancyReviewCommandHandler>> logger,
        [Greedy] UpsertVacancyReviewCommandHandler sut)
    {
        // arrange
        command.VacancyReview.VacancyReference = vacancyReference.ToString();
        command.VacancyReview.Status = ReviewStatus.New;
        
        vacancy.Setup(x => x.Id).Returns(vacancyId);
        queryResult.Setup(x => x.Data).Returns(new GetVacancyByReferenceResult([vacancy.Object]));
        queryResult.Setup(x => x.Errors).Returns([]);
        recruitGqlClient
            .Setup(x => x.GetVacancyByReference.ExecuteAsync(vacancyReference, CancellationToken.None))
            .ReturnsAsync(queryResult.Object);

        apiClient
            .Setup(x => x.PutWithResponseCode<NullResponse>(It.IsAny<PutVacancyreviewsByIdApiRequest>()))
            .ReturnsAsync(new ApiResponse<NullResponse>(null!, HttpStatusCode.OK, null));
        
        apiClient
            .Setup(x => x.PostWithResponseCode<List<NotificationEmail>>(It.IsAny<PostVacanciesByIdCreateNotificationsApiRequest>(), It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<List<NotificationEmail>>(null!, HttpStatusCode.BadRequest, null));

        // act
        await sut.Handle(command, CancellationToken.None);

        // assert
        logger.Verify(x => x.Log(LogLevel.Error, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception>(), It.IsAny<Func<It.IsAnyType, Exception, string>>()!), Times.Once);
        notificationService.Verify(x => x.Send(It.IsAny<SendEmailCommand>()), Times.Never);
    }
}