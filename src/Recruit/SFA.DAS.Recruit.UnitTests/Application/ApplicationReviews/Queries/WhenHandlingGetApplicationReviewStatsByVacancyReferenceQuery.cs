using SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewStatsByVacancyReference;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.InnerApi.Responses;

namespace SFA.DAS.Recruit.UnitTests.Application.ApplicationReviews.Queries;

[TestFixture]
internal class WhenHandlingGetApplicationReviewStatsByVacancyReferenceQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
            GetApplicationReviewStatsByVacancyReferenceQuery query,
            ApplicationReviewsStats apiResponse,
            [Frozen] Mock<IRecruitApiClient> recruitApiClient,
            GetApplicationReviewStatsByVacancyReferenceQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetApplicationreviewsByVacancyReferenceCountApiRequest(query.VacancyReference);
        recruitApiClient
            .Setup(x => x.Get<ApplicationReviewsStats>(
                It.Is<GetApplicationreviewsByVacancyReferenceCountApiRequest>(r => r.GetUrl == expectedGetUrl.GetUrl)))
            .ReturnsAsync(apiResponse);

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Should().BeEquivalentTo(apiResponse, options => options.ExcludingMissingMembers());
    }

    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Null_Returned(
        GetApplicationReviewStatsByVacancyReferenceQuery query,
        GetApplicationReviewsCountApiResponse apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetApplicationReviewStatsByVacancyReferenceQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetApplicationreviewsByVacancyReferenceCountApiRequest(query.VacancyReference);
        recruitApiClient
            .Setup(x => x.Get<ApplicationReviewsStats>(
                It.Is<GetApplicationreviewsByVacancyReferenceCountApiRequest>(r => r.GetUrl == expectedGetUrl.GetUrl)))
            .ReturnsAsync((ApplicationReviewsStats)null!);

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Should().BeEquivalentTo(new GetApplicationReviewStatsByVacancyReferenceQueryResult());
    }
}