using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Requests;
using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Responses;
using SFA.DAS.FindAnApprenticeship.InnerApi.RecruitApi.Responses;
using SFA.DAS.FindAnApprenticeship.Interfaces;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using System.Net;
using static SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Responses.PostGetVacanciesByReferenceApiResponse;
using IRecruitApiClient = SFA.DAS.Recruit.Contracts.Client.IRecruitApiClient<SFA.DAS.Recruit.Contracts.Client.RecruitApiConfiguration>;

namespace SFA.DAS.FindAnApprenticeship.UnitTests.Services.VacancyService
{
    [TestFixture]
    public class WhenGettingMultipleVacancies
    {
        [Test, MoqAutoData]
        public async Task Then_The_Vacancies_Are_Returned_From_FindApprenticeshipApi(
            List<long> vacancyReferences,
            PostGetVacanciesByReferenceApiResponse apiResponse,
            [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> apiClient,
            FindAnApprenticeship.Services.VacancyService service)
        {
            // Arrange
            var expectedRequest = new PostGetVacanciesByReferenceApiRequest(new PostGetVacanciesByReferenceApiRequestBody
            {
                VacancyReferences = vacancyReferences.Select(x => x.ToString()).ToList()
            });

            for (var i = 0; i < vacancyReferences.Count; i++)
            {
                apiResponse.ApprenticeshipVacancies.ToArray()[i].VacancyReference = $"VAC{vacancyReferences[i]}";
            }

            apiClient
                .Setup(client =>
                    client.PostWithResponseCode<PostGetVacanciesByReferenceApiResponse>(
                        It.Is<PostGetVacanciesByReferenceApiRequest>(r => r.PostUrl == expectedRequest.PostUrl), true))
                .ReturnsAsync(new ApiResponse<PostGetVacanciesByReferenceApiResponse>(apiResponse, HttpStatusCode.OK, ""));

            // Act
            var result = await service.GetVacancies(vacancyReferences.Select(x => x.ToString()).ToList());

            // Assert
            result.Should().BeOfType<List<IVacancy>>();
            result.Should().AllBeAssignableTo<ApprenticeshipVacancy>();
            result.Should().BeEquivalentTo(apiResponse.ApprenticeshipVacancies);
        }

        [Test, MoqAutoData]
        public async Task Then_The_Vacancies_Are_Returned_From_Recruit_If_Not_Found_In_FindApprenticeshipApi(
            List<long> vacancyReferences,
            List<Vacancy> closedVacancyResponse,
            [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> apiClient,
            [Frozen] Mock<IRecruitApiClient> recruitApiClient,
            FindAnApprenticeship.Services.VacancyService service)
        {
            // Arrange
            var emptyResponse = new PostGetVacanciesByReferenceApiResponse { ApprenticeshipVacancies = new List<PostGetVacanciesByReferenceApiResponse.ApprenticeshipVacancy>()};
            apiClient
                .Setup(client =>
                    client.PostWithResponseCode<PostGetVacanciesByReferenceApiResponse>(
                        It.IsAny<PostGetVacanciesByReferenceApiRequest>(), true))
                .ReturnsAsync(new ApiResponse<PostGetVacanciesByReferenceApiResponse>(emptyResponse, HttpStatusCode.OK, ""));

            var expectedRecruitApiRequest = new PostVacanciesClosedApiRequest(new PostClosedVacanciesRequest
            {
                VacancyReferences = vacancyReferences
            });

            recruitApiClient.Setup(x =>
                    x.PostWithResponseCode<List<Vacancy>>(
                        It.Is<PostVacanciesClosedApiRequest>(x => x.PostUrl == expectedRecruitApiRequest.PostUrl), true))
                .ReturnsAsync(new ApiResponse<List<Vacancy>>(closedVacancyResponse, HttpStatusCode.OK, ""));

            // Act
            var result = await service.GetVacancies(vacancyReferences.Select(x => x.ToString()).ToList());

            // Assert
            result.Should().BeOfType<List<IVacancy>>();
            result.Should().AllBeAssignableTo<GetClosedVacancyResponse>();
        }

        [Test, MoqAutoData]
        public async Task Then_The_Vacancies_Not_Found_From_FindApprenticeshipApi(
            List<long> vacancyReferences,
            PostGetVacanciesByReferenceApiResponse apiResponse,
            [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> apiClient,
            [Frozen] Mock<IRecruitApiClient> recruitApiClient,
            FindAnApprenticeship.Services.VacancyService service)
        {
            // Arrange
            apiClient
                .Setup(client =>
                    client.PostWithResponseCode<PostGetVacanciesByReferenceApiResponse>(
                        It.IsAny<PostGetVacanciesByReferenceApiRequest>(), true))
                .ReturnsAsync(new ApiResponse<PostGetVacanciesByReferenceApiResponse>((PostGetVacanciesByReferenceApiResponse)null!, HttpStatusCode.OK, ""));

            // Act
            var result = await service.GetVacancies(vacancyReferences.Select(x => x.ToString()).ToList());

            // Assert
            result.Should().AllBeAssignableTo<GetClosedVacancyResponse>();
            result.Count.Should().Be(0);
        }
    }
}