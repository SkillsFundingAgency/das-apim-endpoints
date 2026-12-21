using System.Net;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Application.User.Queries.GetUserByDfeUserId;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.User.Queries;

[TestFixture]
internal class WhenHandlingGetUserByDfEUserId
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetUserByDfeUserIdQuery query,
        RecruitUser apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetUserByDfeUserIdQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetUserByDfeuseridByDfeUserIdApiRequest(query.DfeUserId);
        recruitApiClient
            .Setup(x => x.GetWithResponseCode<RecruitUser>(
                It.Is<GetUserByDfeuseridByDfeUserIdApiRequest>(c => c.GetUrl.Equals(expectedGetUrl.GetUrl))))
            .ReturnsAsync(new ApiResponse<RecruitUser>(apiResponse, HttpStatusCode.OK, string.Empty));

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Should().BeEquivalentTo(apiResponse, options => options.ExcludingMissingMembers());
        recruitApiClient.Verify(x => x.GetWithResponseCode<RecruitUser>(It.IsAny<GetUserByDfeuseridByDfeUserIdApiRequest>()), Times.Once);
    }
}