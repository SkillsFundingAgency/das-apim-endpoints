using System.Collections.Generic;
using System.Net;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Application.User.Queries.GetUsersByProviderUkprn;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.User.Queries;

[TestFixture]
internal class WhenHandlingGetUsersByProviderUkprn
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetUsersByProviderUkprnQuery query,
        List<RecruitUser> apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetUsersByProviderUkprnQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetUserByUkprnByUkprnApiRequest(query.Ukprn, null);
        recruitApiClient
            .Setup(x => x.GetWithResponseCode<List<RecruitUser>>(It.Is<GetUserByUkprnByUkprnApiRequest>(c => c.GetUrl.Equals(expectedGetUrl.GetUrl))))
            .ReturnsAsync(new ApiResponse<List<RecruitUser>>(apiResponse, HttpStatusCode.OK, string.Empty));

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Users.Should().BeEquivalentTo(apiResponse, options => options.ExcludingMissingMembers());
        recruitApiClient.Verify(x => x.GetWithResponseCode<List<RecruitUser>>(It.IsAny<GetUserByUkprnByUkprnApiRequest>()), Times.Once);
    }
}