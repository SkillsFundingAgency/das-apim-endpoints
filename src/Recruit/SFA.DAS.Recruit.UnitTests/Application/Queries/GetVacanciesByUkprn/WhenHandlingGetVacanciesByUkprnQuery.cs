using SFA.DAS.Recruit.Application.Queries.GetVacanciesByUkprn;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.Queries.GetVacanciesByUkprn;

[TestFixture]
internal class WhenHandlingGetVacanciesByUkprnQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetVacanciesByUkprnQuery query,
        PagedResponseOfVacancySummary apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetVacanciesByUkprnQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetProviderByUkprnVacanciesApiRequest(query.Ukprn, query.Page, query.PageSize, query.SortOrder, query.SortColumn, query.FilterBy, query.SearchTerm);
        recruitApiClient
            .Setup(x => x.Get<PagedResponseOfVacancySummary>(It.Is<GetProviderByUkprnVacanciesApiRequest>(c => c.GetUrl.Equals(expectedGetUrl.GetUrl))))
            .ReturnsAsync(apiResponse);

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Should().BeEquivalentTo(apiResponse, options => options.ExcludingMissingMembers());
    }
}