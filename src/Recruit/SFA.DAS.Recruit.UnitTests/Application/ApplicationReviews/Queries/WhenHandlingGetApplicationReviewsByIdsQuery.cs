using System;
using System.Collections.Generic;
using System.Net;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewsByIds;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.ApplicationReviews.Queries;

[TestFixture]
internal class WhenHandlingGetApplicationReviewsByIdsQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        Guid applicationId,
        GetApplicationReviewsByIdsQuery query,
        List<GetApplicationReviewResponse> apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetApplicationReviewsByIdsQueryHandler handler)
    {
        //Arrange
        foreach (var applicationReview in apiResponse)
        {
            applicationReview.ApplicationId = applicationId;
        }
        
        var expectedPostUrl = new PostApplicationreviewsApiRequest { Data = query.ApplicationIds };
        recruitApiClient
            .Setup(x => x.PostWithResponseCode<List<Guid>, List<GetApplicationReviewResponse>>(It.Is<PostApplicationreviewsApiRequest>(r => r.PostUrl == expectedPostUrl.PostUrl), true))
            .ReturnsAsync(new ApiResponse<List<GetApplicationReviewResponse>>(apiResponse, HttpStatusCode.OK, string.Empty));

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.ApplicationReviews.Should().BeEquivalentTo(apiResponse, options => options.ExcludingMissingMembers()
            .ExcludingMissingMembers()
            .Excluding(x => x.Status)
            .Excluding(x => x.TemporaryReviewStatus)
        );
        recruitApiClient.Verify(x => x.PostWithResponseCode<List<Guid>, List<GetApplicationReviewResponse>>(It.IsAny<PostApplicationreviewsApiRequest>(), true), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Null_Returned(
        Guid applicationId,
        GetApplicationReviewsByIdsQuery query,
        List<GetApplicationReviewResponse> apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetApplicationReviewsByIdsQueryHandler handler)
    {
        //Arrange
        foreach (var applicationReview in apiResponse)
        {
            applicationReview.ApplicationId = applicationId;
        }

        var expectedPostUrl = new PostApplicationreviewsApiRequest { Data = query.ApplicationIds };
        recruitApiClient
            .Setup(x => x.PostWithResponseCode<List<Guid>, List<GetApplicationReviewResponse>>(
                It.Is<PostApplicationreviewsApiRequest>(r => r.PostUrl == expectedPostUrl.PostUrl), true))
            .ReturnsAsync(new ApiResponse<List<GetApplicationReviewResponse>>(null!, HttpStatusCode.OK, string.Empty));

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Should().BeEquivalentTo(new GetApplicationReviewsByIdsQueryResult());
        recruitApiClient.Verify(x => x.PostWithResponseCode<List<Guid>, List<GetApplicationReviewResponse>>(It.IsAny<PostApplicationreviewsApiRequest>(), true), Times.Once);
    }
}
