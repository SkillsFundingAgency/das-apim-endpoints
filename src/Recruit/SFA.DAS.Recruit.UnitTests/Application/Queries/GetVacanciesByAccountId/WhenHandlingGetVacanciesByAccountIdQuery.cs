using SFA.DAS.Recruit.Application.Queries.GetVacanciesByAccountId;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.Queries.GetVacanciesByAccountId;

[TestFixture]
internal class WhenHandlingGetVacanciesByUkprnQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetVacanciesByAccountIdQuery query,
        PagedResponseOfVacancySummary apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetVacanciesByAccountIdQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetAccountsByAccountIdVacanciesApiRequest(query.AccountId, query.Page, query.PageSize, query.SortOrder, query.SortColumn, query.FilterBy, query.SearchTerm);
        recruitApiClient
            .Setup(x => x.Get<PagedResponseOfVacancySummary>(It.Is<GetAccountsByAccountIdVacanciesApiRequest>(c => c.GetUrl.Equals(expectedGetUrl.GetUrl))))
            .ReturnsAsync(apiResponse);

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Should().BeEquivalentTo(apiResponse, options => options.ExcludingMissingMembers());
    }
}