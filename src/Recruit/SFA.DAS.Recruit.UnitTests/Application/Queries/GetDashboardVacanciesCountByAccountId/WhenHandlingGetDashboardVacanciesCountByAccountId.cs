using SFA.DAS.Recruit.Application.Queries.GetDashboardVacanciesCountByAccountId;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.UnitTests.Application.Queries.GetDashboardVacanciesCountByAccountId;
[TestFixture]
public class WhenHandlingGetDashboardVacanciesCountByAccountId
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetDashboardVacanciesCountByAccountIdQuery query,
        VacancyDashboardResponse apiResponse,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        GetDashboardVacanciesCountByAccountIdQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetEmployerByAccountIdApplicationreviewsDashboardVacanciesApiRequest(query.AccountId, query.PageNumber, query.PageSize, query.SortColumn, query.IsAscending, query.Status);
        recruitApiClient
            .Setup(x => x.Get<VacancyDashboardResponse>(It.Is<GetEmployerByAccountIdApplicationreviewsDashboardVacanciesApiRequest>(r => r.GetUrl == expectedGetUrl.GetUrl)))
            .ReturnsAsync(apiResponse);

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Items.Should().BeEquivalentTo(apiResponse.Items);
    }

    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Null_Returned(
        GetDashboardVacanciesCountByAccountIdQuery query,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        GetDashboardVacanciesCountByAccountIdQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetEmployerByAccountIdApplicationreviewsDashboardVacanciesApiRequest(query.AccountId, query.PageNumber, query.PageSize, query.SortColumn, query.IsAscending, query.Status);
        recruitApiClient
            .Setup(x => x.Get<VacancyDashboardResponse>(
                It.Is<GetEmployerByAccountIdApplicationreviewsDashboardVacanciesApiRequest>(r => r.GetUrl == expectedGetUrl.GetUrl)))
            .ReturnsAsync((VacancyDashboardResponse)null!);

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Items.Count.Should().Be(0);
    }
}
