using System.Collections.Generic;
using System.Net;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Application.User.Queries.GetUsersByEmployerAccountId;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.User.Queries;

[TestFixture]
internal class WhenHandlingGetUsersByEmployerAccountId
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetUsersByEmployerAccountIdQuery query,
        List<RecruitUser> apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetUsersByEmployerAccountIdQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetUserByEmployeraccountidByEmployerAccountIdApiRequest(query.EmployerAccountId, null);
        recruitApiClient
            .Setup(x => x.GetWithResponseCode<List<RecruitUser>>(It.Is<GetUserByEmployeraccountidByEmployerAccountIdApiRequest>(c => c.GetUrl.Equals(expectedGetUrl.GetUrl))))
            .ReturnsAsync(new ApiResponse<List<RecruitUser>>(apiResponse, HttpStatusCode.OK, string.Empty));

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Users.Should().BeEquivalentTo(apiResponse, options => options.ExcludingMissingMembers());
        recruitApiClient.Verify(x => x.GetWithResponseCode<List<RecruitUser>>(It.IsAny<GetUserByEmployeraccountidByEmployerAccountIdApiRequest>()), Times.Once);
    }
}