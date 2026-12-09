using System;
using SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewById;
using SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewByVacancyReferenceAndCandidateId;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.InnerApi.Requests;
using SFA.DAS.Recruit.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.UnitTests.Application.ApplicationReviews.Queries;

[TestFixture]
public class WhenHandlingGetApplicationReviewsByVacancyReferenceAndCandidateQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        Guid applicationId,
        Guid candidateId,
        GetApplicationReviewByVacancyReferenceAndCandidateIdQuery query,
        GetApplicationReviewResponse apiResponse,
            GetApplicationsByVacancyReferenceApiResponse candidateApiResponse,
            [Frozen] Mock<IRecruitApiClient> recruitApiClient,
            [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
            GetApplicationReviewByVacancyReferenceAndCandidateIdQueryHandler handler)
    {
        //Arrange
        apiResponse.ApplicationId = applicationId;
        apiResponse.CandidateId = candidateId;
        var expectedGetUrl = new GetApplicationreviewsByVacancyReferenceCandidateByCandidateIdApiRequest(query.VacancyReference, query.CandidateId);
        recruitApiClient
            .Setup(x => x.Get<GetApplicationReviewResponse>(It.Is<GetApplicationreviewsByVacancyReferenceCandidateByCandidateIdApiRequest>(r => r.GetUrl == expectedGetUrl.GetUrl)))
            .ReturnsAsync(apiResponse);

        var expectedCandidateGetUrl = new GetApplicationsByVacancyReferenceApiRequest(query.VacancyReference);
        candidateApiClient
            .Setup(x => x.Get<GetApplicationsByVacancyReferenceApiResponse>(It.Is<GetApplicationsByVacancyReferenceApiRequest>(r => r.GetUrl == expectedCandidateGetUrl.GetUrl)))
            .ReturnsAsync(candidateApiResponse);

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.ApplicationReview.Should().BeEquivalentTo(apiResponse, options => options
                .ExcludingMissingMembers()
                .Excluding(x => x.Status)
                .Excluding(x => x.TemporaryReviewStatus)
        );
        actual.ApplicationReview.Status.Should().Be(apiResponse.Status.ToString());
        actual.ApplicationReview.TemporaryReviewStatus.Should().Be(apiResponse.TemporaryReviewStatus.ToString());
        recruitApiClient.Verify(x => x.Get<GetApplicationReviewResponse>(It.IsAny<GetApplicationreviewsByVacancyReferenceCandidateByCandidateIdApiRequest>()), Times.Once);
        candidateApiClient.Verify(x => x.Get<GetApplicationsByVacancyReferenceApiResponse>(It.IsAny<GetApplicationsByVacancyReferenceApiRequest>()), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Null_Returned(
        Guid applicationId,
        Guid candidateId,
        GetApplicationReviewByVacancyReferenceAndCandidateIdQuery query,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicationReviewByVacancyReferenceAndCandidateIdQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetApplicationreviewsByVacancyReferenceCandidateByCandidateIdApiRequest(query.VacancyReference, query.CandidateId);
        recruitApiClient
            .Setup(x => x.Get<GetApplicationReviewResponse>(It.Is<GetApplicationreviewsByVacancyReferenceCandidateByCandidateIdApiRequest>(r => r.GetUrl == expectedGetUrl.GetUrl)))
            .ReturnsAsync((GetApplicationReviewResponse)null!);

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Should().BeEquivalentTo(new GetApplicationReviewByIdQueryResult());
        recruitApiClient.Verify(x => x.Get<GetApplicationReviewResponse>(It.IsAny<GetApplicationreviewsByVacancyReferenceCandidateByCandidateIdApiRequest>()), Times.Once);
        candidateApiClient.Verify(x => x.Get<Recruit.Domain.Application>(It.IsAny<GetApplicationsByVacancyReferenceApiRequest>()), Times.Never);
    }
}