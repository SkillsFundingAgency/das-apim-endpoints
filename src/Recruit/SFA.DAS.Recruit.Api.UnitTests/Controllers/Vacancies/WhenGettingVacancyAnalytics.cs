using Microsoft.AspNetCore.Http.HttpResults;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Recruit.Api.Controllers;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.Api.UnitTests.Controllers.Vacancies;

[TestFixture]
internal class WhenGettingVacancyAnalytics
{
    [Test, MoqAutoData]
    public async Task Then_The_Request_Is_Sent_Correctly(
       long vacancyReference,
       VacancyAnalyticsResponse response,
       Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
       [Greedy] VacanciesController sut)
    {
        // arrange
        GetVacancyanalyticsByVacancyReferenceApiRequest? capturedRequest = null;
        recruitApiClient
            .Setup(x => x.Get<VacancyAnalyticsResponse>(It.IsAny<GetVacancyanalyticsByVacancyReferenceApiRequest>()))
            .Callback<IGetApiRequest>(x => capturedRequest = x as GetVacancyanalyticsByVacancyReferenceApiRequest)
            .ReturnsAsync(response);

        // act
        await sut.GetOne(recruitApiClient.Object, vacancyReference);

        // assert
        capturedRequest.Should().NotBeNull();
        capturedRequest.VacancyReference.Should().Be(vacancyReference);
    }

    [Test, MoqAutoData]
    public async Task Then_The_Results_Are_Returned(
        long vacancyReference,
        VacancyAnalyticsResponse response,
        Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        [Greedy] VacanciesController sut)
    {
        // arrange
        recruitApiClient
            .Setup(x => x.Get<VacancyAnalyticsResponse>(It.IsAny<GetVacancyanalyticsByVacancyReferenceApiRequest>()))
            .Callback<IGetApiRequest>(x => _ = x as GetVacancyanalyticsByVacancyReferenceApiRequest)
            .ReturnsAsync(response);

        // act
        var result = await sut.GetOne(recruitApiClient.Object, vacancyReference) as Ok<VacancyAnalyticsResponse>;

        // assert
        result.Should().NotBeNull();
        result!.Value.Should().BeEquivalentTo(response);
    }

    [Test, MoqAutoData]
    public async Task Then_If_Null_Response_Then_Null_Results_Are_Returned(
        long vacancyReference,
        Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        [Greedy] VacanciesController sut)
    {
        // arrange
        recruitApiClient
            .Setup(x => x.Get<VacancyAnalyticsResponse>(It.IsAny<GetVacancyanalyticsByVacancyReferenceApiRequest>()))
            .ReturnsAsync((VacancyAnalyticsResponse)null!);

        // act
        var result = await sut.GetOne(recruitApiClient.Object, vacancyReference) as Ok<VacancyAnalyticsResponse>;

        // assert
        result.Should().NotBeNull();
    }

    [Test, MoqAutoData]
    public async Task Then_If_Empty_Response_Then_Empty_Results_Are_Returned(
        long vacancyReference,
        VacancyAnalyticsResponse response,
        Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        [Greedy] VacanciesController sut)
    {
        // arrange
        recruitApiClient
            .Setup(x => x.Get<VacancyAnalyticsResponse>(It.IsAny<GetVacancyanalyticsByVacancyReferenceApiRequest>()))
            .ReturnsAsync(new VacancyAnalyticsResponse
            {
                VacancyReference = vacancyReference,
                Analytics = []
            });

        // act
        var result = await sut.GetOne(recruitApiClient.Object, vacancyReference) as Ok<VacancyAnalyticsResponse>;

        // assert
        result.Should().NotBeNull();
        result!.Value.VacancyReference.Should().Be(vacancyReference);
        result!.Value.Analytics.Should().BeEmpty();
    }
}