using System.Net;
using AutoFixture;
using AutoFixture.NUnit3;
using FluentAssertions;
using MediatR;
using Moq;
using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.EmployerFinanceJobs.Commands.PostJob;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.EmployerFinanceJobs.UnitTests.Commands.PostJob;

[TestFixture]
internal class WhenHandlingPostJobCommand
{
    [Test, MoqAutoData]
    public async Task Then_The_Job_Is_Put_To_Funding_Projection(
        PostJobCommand command,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] PostJobCommandHandler handler)
    {
        // Arrange
        fundingProjectionClient
            .Setup(client => client.PutWithResponseCode<NullResponse>(
                It.IsAny<PutJobRequest>()))
            .ReturnsAsync(new ApiResponse<NullResponse>(null!, HttpStatusCode.OK, string.Empty));

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().Be(Unit.Value);
        fundingProjectionClient.Verify(client => client.PutWithResponseCode<NullResponse>(
            It.Is<PutJobRequest>(request =>
                request.Id == command.Id &&
                request.PutUrl == $"api/jobs/{command.Id}" &&
                ((PutJobRequestData)request.Data).AccountId == command.Data.AccountId &&
                ((PutJobRequestData)request.Data).JobName == "ImportLearnersCost" &&
                ((PutJobRequestData)request.Data).LastSuccessfulImportDate == command.Data.LastSuccessfulImportDate &&
                ((PutJobRequestData)request.Data).LastAttemptedDate == command.Data.LastAttemptedDate &&
                ((PutJobRequestData)request.Data).LastAttemptSuccessful == command.Data.LastAttemptSuccessful &&
                ((PutJobRequestData)request.Data).TotalRecordsLastRun == command.Data.TotalRecordsLastRun &&
                ((PutJobRequestData)request.Data).FailedRecordsLastRun == command.Data.FailedRecordsLastRun)),
            Times.Once);
    }

    [Test]
    [MoqInlineAutoData(true, "Completed")]
    [MoqInlineAutoData(false, "Failed")]
    public async Task Then_The_Job_State_Is_Set_From_Whether_The_Last_Attempt_Was_Successful(
        bool lastAttemptSuccessful,
        string expectedJobState,
        Guid id,
        PostJobCommandData data,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] PostJobCommandHandler handler)
    {
        // Arrange
        var command = new PostJobCommand(id, data with { LastAttemptSuccessful = lastAttemptSuccessful });
        fundingProjectionClient
            .Setup(client => client.PutWithResponseCode<NullResponse>(
                It.IsAny<PutJobRequest>()))
            .ReturnsAsync(new ApiResponse<NullResponse>(null!, HttpStatusCode.OK, string.Empty));

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        fundingProjectionClient.Verify(client => client.PutWithResponseCode<NullResponse>(
            It.Is<PutJobRequest>(request =>
                ((PutJobRequestData)request.Data).JobState == expectedJobState)),
            Times.Once);
    }
}
