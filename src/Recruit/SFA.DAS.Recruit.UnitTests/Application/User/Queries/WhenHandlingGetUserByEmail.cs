using System.Net;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Application.User.Queries.GetUserByEmail;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.User.Queries;

[TestFixture]
internal class WhenHandlingGetUserByEmail
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetUserByEmailQuery query,
        RecruitUser apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetUserByEmailQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new PostUserByEmailApiRequest(new GetUserRequest { Email = query.Email, UserType = query.UserType });
        recruitApiClient
            .Setup(x => x.PostWithResponseCode<RecruitUser>(It.Is<PostUserByEmailApiRequest>(c => c.PostUrl.Equals(expectedGetUrl.PostUrl))))
            .ReturnsAsync(new ApiResponse<RecruitUser>(apiResponse, HttpStatusCode.OK, string.Empty));

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Should().BeEquivalentTo(apiResponse, options => options.ExcludingMissingMembers());
        recruitApiClient.Verify(x => x.PostWithResponseCode<RecruitUser>(It.IsAny<PostUserByEmailApiRequest>()), Times.Once);
    }
}