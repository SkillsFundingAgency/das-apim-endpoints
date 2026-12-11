using System.Collections.Generic;
using System.Net;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Application.Queries.GetApplicationReviewsCountByUkprn;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.Queries.GetApplicationReviewsCountByUkprn;

[TestFixture]
public class WhenHandlingGetApplicationReviewsCountByUkprnQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetApplicationReviewsCountByUkprnQuery query,
        List<ApplicationReviewsStats> apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Greedy] GetApplicationReviewsCountByUkprnQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new PostProviderByUkprnApplicationreviewsCountApiRequest
        {
            Ukprn = query.Ukprn,
            Data = query.VacancyReferences
        };
        recruitApiClient
            .Setup(x => x.PostWithResponseCode<List<long>, List<ApplicationReviewsStats>>(
                It.Is<PostProviderByUkprnApplicationreviewsCountApiRequest>(r => r.PostUrl == expectedGetUrl.PostUrl), true))
            .ReturnsAsync(new ApiResponse<List<ApplicationReviewsStats>>(apiResponse, HttpStatusCode.OK, string.Empty));

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.ApplicationReviewStatsList.Should().BeEquivalentTo(apiResponse);
    }

    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Null_Returned(
        GetApplicationReviewsCountByUkprnQuery query,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Greedy] GetApplicationReviewsCountByUkprnQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new PostProviderByUkprnApplicationreviewsCountApiRequest
        {
            Ukprn = query.Ukprn,
            Data = query.VacancyReferences
        };
        recruitApiClient
            .Setup(x => x.PostWithResponseCode<List<long>, List<ApplicationReviewsStats>>(
                It.Is<PostProviderByUkprnApplicationreviewsCountApiRequest>(r => r.PostUrl == expectedGetUrl.PostUrl), true))
            .ReturnsAsync(new ApiResponse<List<ApplicationReviewsStats>>(null!, HttpStatusCode.OK, string.Empty));

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.ApplicationReviewStatsList.Should().BeEquivalentTo(new List<ApplicationReviewsStats>());
    }
}