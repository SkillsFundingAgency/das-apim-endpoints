using SFA.DAS.Recruit.Application.Queries.GetDashboardVacanciesCountByUkprn;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.UnitTests.Application.Queries.GetDashboardVacanciesCountByUkprn;
[TestFixture]
public class WhenHandlingGetDashboardVacanciesCountByUkprn
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetDashboardVacanciesCountByUkprnQuery query,
        VacancyDashboardResponse apiResponse,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        GetDashboardVacanciesCountByUkprnQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetProviderByUkprnApplicationreviewsDashboardVacanciesApiRequest(query.Ukprn, query.PageNumber, query.PageSize, query.SortColumn, query.IsAscending, query.Status);
        recruitApiClient
            .Setup(x => x.Get<VacancyDashboardResponse>(It.Is<GetProviderByUkprnApplicationreviewsDashboardVacanciesApiRequest>(r => r.GetUrl == expectedGetUrl.GetUrl)))
            .ReturnsAsync(apiResponse);

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Items.Should().BeEquivalentTo(apiResponse.Items);
    }

    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Null_Returned(
        GetDashboardVacanciesCountByUkprnQuery query,
        VacancyDashboardResponse apiResponse,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        GetDashboardVacanciesCountByUkprnQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetProviderByUkprnApplicationreviewsDashboardVacanciesApiRequest(query.Ukprn, query.PageNumber, query.PageSize, query.SortColumn, query.IsAscending, query.Status);
        recruitApiClient
            .Setup(x => x.Get<VacancyDashboardResponse>(
                It.Is<GetProviderByUkprnApplicationreviewsDashboardVacanciesApiRequest>(r => r.GetUrl == expectedGetUrl.GetUrl)))
            .ReturnsAsync((VacancyDashboardResponse)null!);

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Items.Count.Should().Be(0);
    }
}
