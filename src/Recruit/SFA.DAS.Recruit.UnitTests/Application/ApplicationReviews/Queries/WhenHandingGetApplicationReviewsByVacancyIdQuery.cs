using System.Collections.Generic;
using SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewsByVacancyId;
using SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewsByVacancyReference;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.ApplicationReviews.Queries
{
    [TestFixture]
    public class WhenHandingGetApplicationReviewsByVacancyIdQuery
    {
        [Test, MoqAutoData]
        public async Task Then_The_Query_Is_Handled_And_Data_Returned(
            GetApplicationReviewsByVacancyIdQuery query,
            List<GetApplicationReviewResponse> apiResponse,
            [Frozen] Mock<IRecruitApiClient> recruitApiClient,
            GetApplicationReviewsByVacancyIdQueryHandler handler)
        {
            //Arrange
            var expectedGetUrl = new GetVacanciesByidByVacancyIdApplicationreviewsApiRequest(query.VacancyId, []);
            recruitApiClient
                .Setup(x => x.Get<List<GetApplicationReviewResponse>>(It.Is<GetVacanciesByidByVacancyIdApplicationreviewsApiRequest>(r => r.GetUrl == expectedGetUrl.GetUrl)))
                .ReturnsAsync(apiResponse);

            //Act
            var actual = await handler.Handle(query, CancellationToken.None);

            //Assert
            actual.ApplicationReviews.Should().BeEquivalentTo(apiResponse, options => options.ExcludingMissingMembers()
                .Excluding(x => x.Status)
                .Excluding(x => x.TemporaryReviewStatus)
            );
        }

        [Test, MoqAutoData]
        public async Task Then_The_Query_Is_Handled_And_Null_Returned(
            GetApplicationReviewsByVacancyIdQuery query,
            List<GetApplicationReviewResponse> apiResponse,
            [Frozen] Mock<IRecruitApiClient> recruitApiClient,
            GetApplicationReviewsByVacancyIdQueryHandler handler)
        {
            //Arrange
            var expectedGetUrl = new GetVacanciesByidByVacancyIdApplicationreviewsApiRequest(query.VacancyId, []);
            recruitApiClient
                .Setup(x => x.Get<List<GetApplicationReviewResponse>>(It.Is<GetVacanciesByidByVacancyIdApplicationreviewsApiRequest>(r => r.GetUrl == expectedGetUrl.GetUrl)))
                .ReturnsAsync((List<GetApplicationReviewResponse>)null!);

            //Act
            var actual = await handler.Handle(query, CancellationToken.None);

            //Assert
            actual.Should().BeEquivalentTo(new GetApplicationReviewsByVacancyReferenceQueryResult([]));
        }
    }
}
