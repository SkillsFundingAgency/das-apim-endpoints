using System.Collections.Generic;
using System.Net;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Application.Queries.GetApplicationReviewsCountByAccountId;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.InnerApi.Responses;

namespace SFA.DAS.Recruit.UnitTests.Application.Queries.GetApplicationReviewsCountByAccountId;

[TestFixture]
public class WhenHandlingGetApplicationReviewsCountByAccountIdQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetApplicationReviewsCountByAccountIdQuery query,
        List<ApplicationReviewsStats> apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Greedy] GetApplicationReviewsCountByAccountIdQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new PostEmployerByAccountIdApplicationreviewsCountApiRequest
        {
            AccountId = query.AccountId,
            ApplicationSharedFilteringStatus = query.ApplicationSharedFilteringStatus,
            Data = query.VacancyReferences
        };
        recruitApiClient
            .Setup(x => x.PostWithResponseCode<List<long>, List<ApplicationReviewsStats>>(
                It.Is<PostEmployerByAccountIdApplicationreviewsCountApiRequest>(r => r.PostUrl == expectedGetUrl.PostUrl), true))
            .ReturnsAsync(new ApiResponse<List<ApplicationReviewsStats>>(apiResponse, HttpStatusCode.OK, string.Empty));

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.ApplicationReviewStatsList.Should().BeEquivalentTo(apiResponse);
    }

    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Null_Returned(
        GetApplicationReviewsCountByAccountIdQuery query,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetApplicationReviewsCountByAccountIdQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new PostEmployerByAccountIdApplicationreviewsCountApiRequest
        {
            AccountId = query.AccountId,
            ApplicationSharedFilteringStatus = query.ApplicationSharedFilteringStatus,
            Data = query.VacancyReferences
        };
        recruitApiClient
            .Setup(x => x.PostWithResponseCode<List<long>, List<ApplicationReviewsStats>>(
                It.Is<PostEmployerByAccountIdApplicationreviewsCountApiRequest>(r => r.PostUrl == expectedGetUrl.PostUrl), true))
            .ReturnsAsync(new ApiResponse<List<ApplicationReviewsStats>>(null!, HttpStatusCode.OK, string.Empty));

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.ApplicationReviewStatsList.Should().BeEquivalentTo(new List<ApplicationReviewStats>());
    }
}