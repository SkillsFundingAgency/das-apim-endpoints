using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.FindApprenticeshipJobs.Application.Queries;
using SFA.DAS.FindApprenticeshipJobs.InnerApi.Requests;
using SFA.DAS.FindApprenticeshipJobs.InnerApi.Responses;
using SFA.DAS.FindApprenticeshipJobs.Interfaces;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;
using System.Net;

namespace SFA.DAS.FindApprenticeshipJobs.UnitTests.Application;

[TestFixture]
public class WhenHandlingGetLiveVacancy
{
    [Test, MoqAutoData]
    public async Task Then_Vacancy_Is_Returned(
        GetLiveVacancyQuery query,
        GetLiveVacancyApiResponse apiResponse,
        GetStandardsListResponse standards,
        [Frozen] Mock<ICourseService> mockCourseService,
        [Frozen] Mock<IRecruitApiClient<RecruitApiV2Configuration>> mockApiClient,
        [Frozen] Mock<ILiveVacancyMapper> mockVacancyMapper,
        FindApprenticeshipJobs.Application.Shared.LiveVacancy mapperResult,
        GetLiveVacancyQueryHandler sut)
    {
        mockApiClient.Setup(x =>
                x.GetWithResponseCode<GetLiveVacancyApiResponse>(
                    It.Is<GetLiveVacancyApiRequest>(r =>
                        r.GetUrl == $"api/vacancies/{query.VacancyReference}/live")))
            .ReturnsAsync(new ApiResponse<GetLiveVacancyApiResponse>(apiResponse, HttpStatusCode.OK, ""));
        mockCourseService
            .Setup(x => x.GetActiveStandards<GetStandardsListResponse>(nameof(GetStandardsListResponse)))
            .ReturnsAsync(standards);

        mockVacancyMapper.Setup(x => x.Map(It.Is<LiveVacancy>(v => v == apiResponse), standards))
            .Returns(mapperResult);

        var result = await sut.Handle(query, CancellationToken.None);

        result.LiveVacancy.Should().BeEquivalentTo(mapperResult);
    }

    [Test, MoqAutoData]
    public async Task Then_If_Not_Found_Empty_Ok_Is_Thrown(GetLiveVacancyQuery query,
        ApiResponse<GetLiveVacancyApiResponse> apiResponse,
        GetStandardsListResponse standards,
        [Frozen] Mock<ICourseService> mockCourseService,
        [Frozen] Mock<IRecruitApiClient<RecruitApiV2Configuration>> mockApiClient,
        [Frozen] Mock<ILiveVacancyMapper> mockVacancyMapper,
        FindApprenticeshipJobs.Application.Shared.LiveVacancy mapperResult,
        GetLiveVacancyQueryHandler sut)
    {
        mockApiClient.Setup(x =>
                x.GetWithResponseCode<GetLiveVacancyApiResponse>(
                    It.Is<GetLiveVacancyApiRequest>(r =>
                        r.GetUrl == $"api/vacancies/{query.VacancyReference}/live")))
            .ReturnsAsync(new ApiResponse<GetLiveVacancyApiResponse>(null!, HttpStatusCode.NotFound, ""));
        mockCourseService
            .Setup(x => x.GetActiveStandards<GetStandardsListResponse>(nameof(GetStandardsListResponse)))
            .ReturnsAsync(standards);

        mockVacancyMapper.Setup(x => x.Map(It.Is<LiveVacancy>(v => v == apiResponse.Body), standards))
            .Returns(mapperResult);

        var result = await sut.Handle(query, CancellationToken.None);

        result.LiveVacancy.Should().BeNull();
    }

    [Test, MoqAutoData]
    public async Task Then_Request_Is_Retried_And_Vacancy_Is_Returned(GetLiveVacancyQuery query,
        GetStandardsListResponse standards,
        GetLiveVacancyApiResponse vacancyApiResponse,
        [Frozen] Mock<ICourseService> mockCourseService,
        [Frozen] Mock<IRecruitApiClient<RecruitApiV2Configuration>> mockApiClient,
        [Frozen] Mock<ILiveVacancyMapper> mockVacancyMapper,
        FindApprenticeshipJobs.Application.Shared.LiveVacancy mapperResult,
        GetLiveVacancyQueryHandler sut)
    {
        // Arrange — first two calls return 404, third succeeds
        mockApiClient
            .SetupSequence(x => x.GetWithResponseCode<GetLiveVacancyApiResponse>(
                It.Is<GetLiveVacancyApiRequest>(r =>
                    r.GetUrl == $"api/vacancies/{query.VacancyReference}/live")))
            .ReturnsAsync(new ApiResponse<GetLiveVacancyApiResponse>(
                default!, HttpStatusCode.NotFound, string.Empty))
            .ReturnsAsync(new ApiResponse<GetLiveVacancyApiResponse>(
                default!, HttpStatusCode.NotFound, string.Empty))
            .ReturnsAsync(new ApiResponse<GetLiveVacancyApiResponse>(
                vacancyApiResponse, HttpStatusCode.OK, string.Empty));

        mockCourseService
            .Setup(x => x.GetActiveStandards<GetStandardsListResponse>(
                nameof(GetStandardsListResponse)))
            .ReturnsAsync(standards);

        mockVacancyMapper
            .Setup(x => x.Map(vacancyApiResponse, standards))
            .Returns(mapperResult);

        // Act
        var result = await sut.Handle(query, CancellationToken.None);

        // Assert — vacancy returned after retries
        result.LiveVacancy.Should().BeEquivalentTo(mapperResult);

        // Assert — client was called 3 times (2 failures + 1 success)
        mockApiClient.Verify(
            x => x.GetWithResponseCode<GetLiveVacancyApiResponse>(
                It.Is<GetLiveVacancyApiRequest>(r =>
                    r.GetUrl == $"api/vacancies/{query.VacancyReference}/live")),
            Times.Exactly(3));
    }
}