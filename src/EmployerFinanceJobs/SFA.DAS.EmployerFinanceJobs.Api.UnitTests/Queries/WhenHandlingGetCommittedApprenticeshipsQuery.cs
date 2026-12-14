using AutoFixture.NUnit3;
using FluentAssertions;
using Moq;
using SFA.DAS.EmployerFinanceJobs.Domain.Enums;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.EmployerFinanceJobs.Queries.GetCommittedApprenticeships;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.EmployerFinanceJobs.UnitTests.Queries;

[TestFixture]
internal class WhenHandlingGetCommittedApprenticeshipsQuery
{
    private const long AccountId = 12345;

    [Test]
    [MoqInlineAutoData(null)]
    [MoqInlineAutoData("0001-01-01T00:00:00")]
    public async Task Then_All_Learners_Are_Requested_When_The_Account_Has_Never_Been_Imported(
        string? lastSuccessfulImportDate,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Greedy] GetCommittedApprenticeshipsQueryHandler handler)
    {
        // Arrange
        var query = new GetCommittedApprenticeshipsQuery(AccountId, false,
            lastSuccessfulImportDate is null ? null : DateTime.Parse(lastSuccessfulImportDate), 1, 100);
        SetupCommitments(commitmentsClient, []);

        // Act
        await handler.Handle(query, CancellationToken.None);

        // Assert
        commitmentsClient.Verify(c => c.Get<GetCommittedLearnersCostByAccountIdResponse>(
            It.Is<GetCommittedLearnersCostByAccountIdRequest>(r => r.Statuses != null && r.LastUpdated == null)), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_Learners_Updated_Since_The_Day_Before_The_Last_Successful_Import_Are_Requested(
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Greedy] GetCommittedApprenticeshipsQueryHandler handler)
    {
        // Arrange
        var lastSuccessfulImportDate = new DateTime(2026, 3, 15, 10, 30, 0, DateTimeKind.Utc);
        SetupCommitments(commitmentsClient, []);

        // Act
        await handler.Handle(new GetCommittedApprenticeshipsQuery(AccountId, false, lastSuccessfulImportDate, 1, 100), CancellationToken.None);

        // Assert
        commitmentsClient.Verify(c => c.Get<GetCommittedLearnersCostByAccountIdResponse>(
            It.Is<GetCommittedLearnersCostByAccountIdRequest>(r => r.LastUpdated == lastSuccessfulImportDate.AddDays(-1))), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_The_Accounts_Own_Learners_Are_Requested_For_The_Page(
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Greedy] GetCommittedApprenticeshipsQueryHandler handler)
    {
        // Arrange
        SetupCommitments(commitmentsClient, []);

        // Act
        await handler.Handle(new GetCommittedApprenticeshipsQuery(AccountId, false, null, 3, 50), CancellationToken.None);

        // Assert
        commitmentsClient.Verify(c => c.Get<GetCommittedLearnersCostByAccountIdResponse>(
            It.Is<GetCommittedLearnersCostByAccountIdRequest>(r =>
                r.AccountId == AccountId &&
                r.TransferSenderId == null &&
                r.PageNumber == 3 &&
                r.PageItemCount == 50 &&
                r.Statuses!.Count == 5 &&
                !r.Statuses.Contains(ApprenticeshipStatus.Unknown))), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_The_Transfers_Out_Are_Requested_By_Transfer_Sender(
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Greedy] GetCommittedApprenticeshipsQueryHandler handler)
    {
        // Arrange
        SetupCommitments(commitmentsClient, []);

        // Act
        await handler.Handle(new GetCommittedApprenticeshipsQuery(AccountId, true, null, 1, 100), CancellationToken.None);

        // Assert
        commitmentsClient.Verify(c => c.Get<GetCommittedLearnersCostByAccountIdResponse>(
            It.Is<GetCommittedLearnersCostByAccountIdRequest>(r =>
                r.AccountId == null &&
                r.TransferSenderId == AccountId)), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_Learners_Funded_By_A_Transfer_From_Another_Account_Are_Excluded(
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Greedy] GetCommittedApprenticeshipsQueryHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        var transferFundedLearner = CreateApprenticeship(2);
        transferFundedLearner.TransferSenderId = AccountId + 1;
        SetupCommitments(commitmentsClient, [learner, transferFundedLearner], totalFound: 2);

        // Act
        var result = await handler.Handle(new GetCommittedApprenticeshipsQuery(AccountId, false, null, 1, 100), CancellationToken.None);

        // Assert
        result.TotalApprenticeshipsFound.Should().Be(2);
        var apprenticeship = result.Apprenticeships.Should().ContainSingle().Subject;
        apprenticeship.Id.Should().Be(learner.Id);
        apprenticeship.IsTransfer.Should().BeFalse();
    }

    [Test, MoqAutoData]
    public async Task Then_Transfers_Out_Are_Kept_And_Flagged_As_Transfers(
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Greedy] GetCommittedApprenticeshipsQueryHandler handler)
    {
        // Arrange
        // Transfers out always have this account as the sender, so they must not be filtered
        var transferOut = CreateApprenticeship(3);
        transferOut.TransferSenderId = AccountId;
        SetupCommitments(commitmentsClient, [transferOut]);

        // Act
        var result = await handler.Handle(new GetCommittedApprenticeshipsQuery(AccountId, true, null, 1, 100), CancellationToken.None);

        // Assert
        var apprenticeship = result.Apprenticeships.Should().ContainSingle().Subject;
        apprenticeship.Id.Should().Be(transferOut.Id);
        apprenticeship.IsTransfer.Should().BeTrue();
    }

    [Test, MoqAutoData]
    public async Task Then_The_Details_Needed_For_The_Summary_Are_Returned(
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Greedy] GetCommittedApprenticeshipsQueryHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        learner.FreezedDate = new DateTime(2025, 6, 1);
        SetupCommitments(commitmentsClient, [learner]);

        // Act
        var result = await handler.Handle(new GetCommittedApprenticeshipsQuery(AccountId, false, null, 1, 100), CancellationToken.None);

        // Assert
        result.Apprenticeships.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            learner.Id,
            learner.Uln,
            learner.DateOfBirth,
            learner.StartDate,
            learner.EndDate,
            learner.ProviderId,
            learner.ApprovedOn,
            learner.LearningType,
            learner.ApprenticeshipStatus,
            learner.TotalAgreedPrice,
            learner.FreezedDate,
        });
    }

    [Test, MoqAutoData]
    public async Task Then_Learners_With_No_Approved_On_Date_Are_Skipped(
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Greedy] GetCommittedApprenticeshipsQueryHandler handler)
    {
        // Arrange
        var approved = CreateApprenticeship(1);
        var notApproved = CreateApprenticeship(2);
        notApproved.ApprovedOn = null;
        SetupCommitments(commitmentsClient, [approved, notApproved]);

        // Act
        var result = await handler.Handle(new GetCommittedApprenticeshipsQuery(AccountId, false, null, 1, 100), CancellationToken.None);

        // Assert
        result.Apprenticeships.Should().ContainSingle().Which.Id.Should().Be(approved.Id);
    }

    [Test, MoqAutoData]
    public async Task Then_No_Apprenticeships_Are_Returned_When_Commitments_Returns_Nothing(
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Greedy] GetCommittedApprenticeshipsQueryHandler handler)
    {
        // Arrange
        commitmentsClient
            .Setup(c => c.Get<GetCommittedLearnersCostByAccountIdResponse>(It.IsAny<GetCommittedLearnersCostByAccountIdRequest>()))
            .ReturnsAsync((GetCommittedLearnersCostByAccountIdResponse)null!);

        // Act
        var result = await handler.Handle(new GetCommittedApprenticeshipsQuery(AccountId, false, null, 1, 100), CancellationToken.None);

        // Assert
        result.TotalApprenticeshipsFound.Should().Be(0);
        result.Apprenticeships.Should().BeEmpty();
    }

    private static void SetupCommitments(
        Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> client,
        List<GetCommittedLearnersCostByAccountIdResponse.ApprenticeshipDetailsResponse> apprenticeships,
        int? totalFound = null) =>
        client
            .Setup(c => c.Get<GetCommittedLearnersCostByAccountIdResponse>(It.IsAny<GetCommittedLearnersCostByAccountIdRequest>()))
            .ReturnsAsync(new GetCommittedLearnersCostByAccountIdResponse
            {
                Apprenticeships = apprenticeships,
                TotalApprenticeshipsFound = totalFound ?? apprenticeships.Count
            });

    private static GetCommittedLearnersCostByAccountIdResponse.ApprenticeshipDetailsResponse CreateApprenticeship(long id) =>
        new()
        {
            Id = id,
            ProviderId = id,
            Uln = "1234567890",
            DateOfBirth = new DateTime(2000, 1, 1),
            StartDate = new DateTime(2024, 1, 1),
            EndDate = new DateTime(2026, 1, 1),
            ApprovedOn = new DateTime(2023, 12, 1),
            ApprenticeshipStatus = ApprenticeshipStatus.Live,
            Cost = 1000,
            TotalAgreedPrice = 1200,
            FreezedDate = null
        };
}
