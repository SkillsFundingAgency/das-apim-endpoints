using System.Net;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using SFA.DAS.Apim.Shared.Exceptions;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Application.ApplicationReview.Command.PatchApplicationReview;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.UnitTests.Application.ApplicationReviews.Command;

[TestFixture]
public class WhenHandlingPatchApplicationReviewCommand
{
    [Test, MoqAutoData]
    public async Task Then_The_Command_Is_Handled_And_The_Api_Called_And_Success(
        PatchApplicationReviewCommand command,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        PatchApplicationReviewCommandHandler handler)
    {
        // arrange
        command = command with
        {
            TemporaryReviewStatus = nameof(ApplicationReviewStatus.InReview),
            Status = nameof(ApplicationReviewStatus.New)
        };
        recruitApiClient
            .Setup(x => x.PatchWithResponseCode(It.IsAny<PatchApplicationreviewsByApplicationIdApiRequest>()))
            .ReturnsAsync(new ApiResponse<string>(null!, HttpStatusCode.Accepted, ""));

        // act
        await handler.Handle(command, CancellationToken.None);

        // assert
        recruitApiClient.Verify(x => x.PatchWithResponseCode(It.IsAny<PatchApplicationreviewsByApplicationIdApiRequest>()), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_The_Api_Response_NotFound_CommandResult_Is_Returned_As_Expected(
        PatchApplicationReviewCommand command,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        PatchApplicationReviewCommandHandler handler)
    {
        // arrange
        command = command with
        {
            TemporaryReviewStatus = nameof(ApplicationReviewStatus.InReview),
            Status = nameof(ApplicationReviewStatus.New)
        };
        var expectedPatchRequest = new PatchApplicationreviewsByApplicationIdApiRequest
        {
            ApplicationId = command.Id,
            Data = new JsonPatchDocument<ApplicationReview>()
        };

        recruitApiClient
            .Setup(client => client.PatchWithResponseCode(It.Is<PatchApplicationreviewsByApplicationIdApiRequest>(r => r.PatchUrl == expectedPatchRequest.PatchUrl)))
            .ReturnsAsync(new ApiResponse<string>("", HttpStatusCode.NotFound, string.Empty));

        // act
        await handler.Handle(command, CancellationToken.None);
        
        // assert
        recruitApiClient.Verify(client => client.PatchWithResponseCode(It.Is<PatchApplicationreviewsByApplicationIdApiRequest>(r => r.PatchUrl == expectedPatchRequest.PatchUrl)), Times.Once);
    }
        
    [Test, MoqAutoData]
    public async Task Then_The_Api_Response_IsNotSuccess_CommandResult_Is_Returned_As_Expected(
        PatchApplicationReviewCommand command,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        PatchApplicationReviewCommandHandler handler)
    {
        // arrange
        command = command with
        {
            TemporaryReviewStatus = nameof(ApplicationReviewStatus.InReview),
            Status = nameof(ApplicationReviewStatus.New)
        };
        var expectedPatchRequest = new PatchApplicationreviewsByApplicationIdApiRequest
        {
            ApplicationId = command.Id,
            Data = new JsonPatchDocument<ApplicationReview>()
        };

        recruitApiClient
            .Setup(client => client.PatchWithResponseCode(It.Is<PatchApplicationreviewsByApplicationIdApiRequest>(r => r.PatchUrl == expectedPatchRequest.PatchUrl)))
            .ReturnsAsync(new ApiResponse<string>("", HttpStatusCode.InternalServerError, string.Empty));

        // act
        var act = async () => { await handler.Handle(command, CancellationToken.None); };
        
        // assert
        await act.Should().ThrowAsync<ApiResponseException>();
    }
    
    [Test]
    [MoqInlineAutoData("")]
    [MoqInlineAutoData(" ")]
    [MoqInlineAutoData(null)]
    public async Task Then_The_Temporary_Status_Is_Set_To_Null(
        string? temporaryStatus,
        PatchApplicationReviewCommand command,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        PatchApplicationReviewCommandHandler handler)
    {
        // arrange
        command = command with
        {
            TemporaryReviewStatus = temporaryStatus,
            Status = nameof(ApplicationReviewStatus.New)
        };
        
        var expectedPatchRequest = new PatchApplicationreviewsByApplicationIdApiRequest
        {
            ApplicationId = command.Id,
            Data = new JsonPatchDocument<ApplicationReview>()
        };

        PatchApplicationreviewsByApplicationIdApiRequest? capturedRequest = null;
        recruitApiClient
            .Setup(client => client.PatchWithResponseCode(It.Is<PatchApplicationreviewsByApplicationIdApiRequest>(r => r.PatchUrl == expectedPatchRequest.PatchUrl)))
            .Callback<IPatchApiRequest<JsonPatchDocument<ApplicationReview>>>(x => capturedRequest = x as PatchApplicationreviewsByApplicationIdApiRequest)
            .ReturnsAsync(new ApiResponse<string>(null!, HttpStatusCode.Accepted, ""));
        
        // act
        await handler.Handle(command, CancellationToken.None);
        
        // assert
        capturedRequest.Should().NotBeNull();
        capturedRequest.Data.Operations.Should().Contain(x => x.path == "/temporaryReviewStatus" && x.value == null);
    }
}