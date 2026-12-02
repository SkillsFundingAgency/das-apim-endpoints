using SFA.DAS.FindAnApprenticeship.Extensions;
using SFA.DAS.FindAnApprenticeship.InnerApi.RecruitApi.Responses;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using IRecruitApiClient = SFA.DAS.Recruit.Contracts.Client.IRecruitApiClient<SFA.DAS.Recruit.Contracts.Client.RecruitApiConfiguration>;

namespace SFA.DAS.FindAnApprenticeship.UnitTests.Services.VacancyService
{
    [TestFixture]
    public class WhenGettingAClosedVacancy
    {
        [Test, MoqAutoData]
        public async Task Then_The_ClosedVacancy_Is_Returned_From_Recruit(
            long vacancyReference,
            Vacancy closedVacancyResponse,
            [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> apiClient,
            [Frozen] Mock<IRecruitApiClient> recruitApiClient,
            FindAnApprenticeship.Services.VacancyService service)
        {
            // Arrange
            var expectedRecruitApiRequest = new GetVacanciesByVacancyReferenceClosedApiRequest(vacancyReference);
            recruitApiClient.Setup(x =>
                    x.Get<Vacancy>(
                        It.Is<GetVacanciesByVacancyReferenceClosedApiRequest>(closedVacancyRequest => closedVacancyRequest.GetUrl == expectedRecruitApiRequest.GetUrl)))
                .ReturnsAsync(closedVacancyResponse);

            // Act
            var result = await service.GetClosedVacancy($"VAC{vacancyReference}");

            // Assert
            result.Should().BeOfType<GetClosedVacancyResponse>();
            result.Should().BeEquivalentTo(closedVacancyResponse.ToVacancy(), options => options
                .Excluding(v => v.EmployerLocations)
                .Excluding(v => v.Address)
                .Excluding(v => v.Postcode)
            );
        }
    }
}