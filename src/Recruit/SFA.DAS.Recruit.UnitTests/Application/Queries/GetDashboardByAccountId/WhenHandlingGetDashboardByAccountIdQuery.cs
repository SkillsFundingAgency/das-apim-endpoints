using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Recruit.Application.Queries.GetDashboardByAccountId;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.UnitTests.Application.Queries.GetDashboardByAccountId
{
    [TestFixture]
    public class WhenHandlingGetDashboardByUkprnQuery
    {
        [Test, MoqAutoData]
        public async Task Then_The_Query_Is_Handled_And_Data_Returned(
            GetDashboardByAccountIdQuery query,
            EmployerDashboardModel apiResponse,
            GetEmployerAlertsApiResponse alertsApiResponse,
            [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
            GetDashboardByAccountIdQueryHandler handler)
        {
            //Arrange
            GetEmployerByAccountIdApplicationreviewsDashboardApiRequest? capturedRequest = null;
            recruitApiClient
                .Setup(x => x.Get<EmployerDashboardModel>(It.IsAny<GetEmployerByAccountIdApplicationreviewsDashboardApiRequest>()))
                .Callback<IGetApiRequest>(x => capturedRequest = x as GetEmployerByAccountIdApplicationreviewsDashboardApiRequest)
                .ReturnsAsync(apiResponse);

            //Act
            var actual = await handler.Handle(query, CancellationToken.None);

            //Assert
            capturedRequest.Should().NotBeNull();
            capturedRequest.AccountId.Should().Be(query.AccountId);
            actual.Should().BeEquivalentTo(apiResponse, options => options.ExcludingMissingMembers());
        }
    }
}