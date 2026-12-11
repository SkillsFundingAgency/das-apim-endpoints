using SFA.DAS.Recruit.Application.Queries.GetAlertsByUkprn;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.Queries.GetAlertsByUkprn;

[TestFixture]
internal class WhenHandlingGetAlertsByUkprn
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetAlertsByUkprnQuery query,
        ProviderAlertsModel alertsApiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetAlertsByUkprnQueryHandler handler)
    {
        //Arrange
        var expectedAlertsUrl = new GetProviderByUkprnAlertsApiRequest(query.Ukprn, query.UserId);
        recruitApiClient
            .Setup(x => x.Get<ProviderAlertsModel>(
                It.Is<GetProviderByUkprnAlertsApiRequest>(c => c.GetUrl.Equals(expectedAlertsUrl.GetUrl))))
            .ReturnsAsync(alertsApiResponse);

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Should().BeEquivalentTo(alertsApiResponse, options => options.ExcludingMissingMembers());
        actual.ProviderTransferredVacanciesAlert.Should().Be(alertsApiResponse.ProviderTransferredVacanciesAlert);
        actual.WithdrawnVacanciesAlert.Should().Be(alertsApiResponse.WithdrawnVacanciesAlert);
    }
}
