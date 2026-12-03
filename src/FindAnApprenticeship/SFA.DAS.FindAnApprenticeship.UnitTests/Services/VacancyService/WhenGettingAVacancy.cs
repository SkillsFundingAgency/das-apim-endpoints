using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Requests;
using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;

using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.UnitTests.Services.VacancyService
{
    [TestFixture]
    public class WhenGettingAVacancy
    {
        [Test, MoqAutoData]
        public async Task Then_The_Vacancy_Is_Returned_From_FindApprenticeshipApi(
            string vacancyReference,
            GetApprenticeshipVacancyItemResponse apiResponse,
            [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> apiClient,
            FindAnApprenticeship.Services.VacancyService service)
        {
            // Arrange
            var expectedRequest = new GetVacancyRequest(vacancyReference);

            apiClient
                .Setup(client =>
                    client.Get<GetApprenticeshipVacancyItemResponse>(
                        It.Is<GetVacancyRequest>(r => r.GetUrl == expectedRequest.GetUrl)))
                .ReturnsAsync(apiResponse);

            // Act
            var result = await service.GetVacancy(vacancyReference);

            // Assert
            result.Should().BeOfType<GetApprenticeshipVacancyItemResponse>();
            result.Should().BeEquivalentTo(apiResponse);
        }
    }
}