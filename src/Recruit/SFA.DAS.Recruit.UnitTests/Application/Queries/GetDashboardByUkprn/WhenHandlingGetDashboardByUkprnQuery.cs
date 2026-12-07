using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Recruit.Application.Queries.GetDashboardByUkprn;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.Queries.GetDashboardByUkprn;

[TestFixture]
public class WhenHandlingGetDashboardByUkprnQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetDashboardByUkprnQuery query,
        ProviderDashboardModel apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetDashboardByUkprnQueryHandler handler)
    {
        //Arrange
        GetProviderByUkprnApplicationreviewsDashboardApiRequest? capturedRequest = null;
        recruitApiClient
            .Setup(x => x.Get<ProviderDashboardModel>(It.IsAny<GetProviderByUkprnApplicationreviewsDashboardApiRequest>()))
            .Callback<IGetApiRequest>(x => capturedRequest = x as GetProviderByUkprnApplicationreviewsDashboardApiRequest)
            .ReturnsAsync(apiResponse);

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        capturedRequest.Should().NotBeNull();
        capturedRequest.Ukprn.Should().Be(query.Ukprn);
        actual.Should().BeEquivalentTo(apiResponse, options => options.ExcludingMissingMembers());
    }
}