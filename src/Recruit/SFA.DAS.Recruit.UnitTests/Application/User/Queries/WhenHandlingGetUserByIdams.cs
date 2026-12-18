using System.Net;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Application.User.Queries.GetUserByIdamsId;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.User.Queries;

[TestFixture]
internal class WhenHandlingGetUserByIdams
{
    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Handled_And_Data_Returned(
        GetUserByIdamsIdQuery query,
        RecruitUser apiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        GetUserByIdamsIdQueryHandler handler)
    {
        //Arrange
        var expectedGetUrl = new GetUserByIdamsByIdamsApiRequest(query.IdamsId);
        recruitApiClient
            .Setup(x => x.GetWithResponseCode<RecruitUser>(It.Is<GetUserByIdamsByIdamsApiRequest>(c => c.GetUrl.Equals(expectedGetUrl.GetUrl))))
            .ReturnsAsync(new ApiResponse<RecruitUser>(apiResponse, HttpStatusCode.OK, string.Empty));

        //Act
        var actual = await handler.Handle(query, CancellationToken.None);

        //Assert
        actual.Should().BeEquivalentTo(apiResponse, options => options.ExcludingMissingMembers());
        recruitApiClient.Verify(x => x.GetWithResponseCode<RecruitUser>(It.IsAny<GetUserByIdamsByIdamsApiRequest>()), Times.Once);
    }
}