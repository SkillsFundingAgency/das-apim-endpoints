using System.Net;
using SFA.DAS.Apim.Shared.Exceptions;
using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Application.User.Commands.UpsertUser;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.UnitTests.Application.User.Commands;

public class WhenHandlingUpsertUserCommand
{
    [Test, MoqAutoData]
    public async Task Then_The_Command_Is_Handled_And_Api_Called(
        UpsertUserCommand command,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        UpsertUserCommandHandler handler)
    {
        // arrange
        command.User.UserType = null;
        PutUserByIdApiRequest? capturedRequest = null;
        recruitApiClient
            .Setup(x => x.PutWithResponseCode<NullResponse>(It.IsAny<PutUserByIdApiRequest>()))
            .Callback<IPutApiRequest>(r => capturedRequest = r as PutUserByIdApiRequest)
            .ReturnsAsync(new ApiResponse<NullResponse>(null!, HttpStatusCode.Created, ""));

        // act
        await handler.Handle(command, CancellationToken.None);

        // assert
        capturedRequest.Should().NotBeNull();
        capturedRequest.Id.Should().Be(command.Id);
        capturedRequest.Data.Should().BeEquivalentTo(command.User);
    }
    
    [Test, MoqAutoData]
    public async Task Then_An_Error_Is_Thrown_Is_The_Call_Is_Unsuccessful(
        UpsertUserCommand command,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        UpsertUserCommandHandler handler)
    {
        // arrange
        command.User.UserType = null;
        recruitApiClient
            .Setup(x => x.PutWithResponseCode<NullResponse>(It.IsAny<PutUserByIdApiRequest>()))
            .ReturnsAsync(new ApiResponse<NullResponse>(null!, HttpStatusCode.BadRequest, "Some error text"));

        // act
        var action = async () => await handler.Handle(command, CancellationToken.None);

        // assert
        await action.Should().ThrowAsync<ApiResponseException>();
    }
}