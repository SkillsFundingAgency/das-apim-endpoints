using System.Collections.Generic;
using System.Net;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Events;
using SFA.DAS.Recruit.Handlers;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.UnitTests.Handlers;

public class WhenHandlingSharedApplicationReviewedEventHandler
{
    [Test, MoqAutoData]
    public async Task Then_The_Call_Is_Made_To_Create_The_Notifications(
        SharedApplicationReviewedEvent @event,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> apiClient,
        [Greedy] SharedApplicationReviewedEventHandler sut)
    {
        // arrange
        var apiResponse = new ApiResponse<List<NotificationEmail>>([], HttpStatusCode.OK, null);
        PostApplicationreviewsByIdCreateNotificationsApiRequest? capturedRequest = null;
        apiClient
            .Setup(x => x.PostWithResponseCode<List<NotificationEmail>>(It.IsAny<PostApplicationreviewsByIdCreateNotificationsApiRequest>(), true))
            .Callback<IPostApiRequest, bool>((x, _) => capturedRequest = x as PostApplicationreviewsByIdCreateNotificationsApiRequest)
            .ReturnsAsync(apiResponse);
        
        // act
        await sut.Handle(@event, CancellationToken.None);

        // assert
        capturedRequest.Should().NotBeNull();
        capturedRequest.Id.Should().Be(@event.ApplicationReviewId);
    }
}
