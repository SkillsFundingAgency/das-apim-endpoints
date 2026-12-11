using AutoFixture.NUnit3;
using FluentAssertions;
using Moq;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.EmployerFinanceJobs.Commands.ProcessAwaitingPayment;
using SFA.DAS.EmployerFinanceJobs.Domain.Enums;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Constants;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;
using System.Net;

namespace SFA.DAS.EmployerFinanceJobs.UnitTests.Commands.ProcessAwaitingPayment;

[TestFixture]
internal class WhenHandlingProcessAwaitingPaymentCommand
{
    private const long AccountId = 12345;
    // The October period end pays in November
    private static readonly DateOnly PaymentDate = new(2025, 11, 1);

    [Test, MoqAutoData]
    public async Task Then_The_Summary_Is_Updated_With_The_Latest_Period_End_Payment(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessAwaitingPaymentCommandHandler handler)
    {
        // Arrange
        var summary = CreateSummary(10);
        SetupPayments(financeClient, summary.ApprenticeshipId,
            CreatePayment(summary.ApprenticeshipId, 2025, 9, 100, new DateTime(2025, 10, 6)),
            CreatePayment(summary.ApprenticeshipId, 2025, 10, 120, new DateTime(2025, 11, 6)));
        var putRequests = CapturePutRequests(fundingProjectionClient);

        // Act
        var result = await handler.Handle(new ProcessAwaitingPaymentCommand(AccountId, PaymentDate, [summary]), CancellationToken.None);

        // Assert
        result.RecordsProcessed.Should().Be(1);
        result.FailedRecordsCount.Should().Be(0);
        var put = putRequests.Should().ContainSingle().Subject;
        put.AccountId.Should().Be(AccountId);
        put.ApprenticeshipId.Should().Be(summary.ApprenticeshipId);
        var data = (PutApprenticeshipPaymentSummaryRequestData)put.Data;
        data.Should().BeEquivalentTo(new PutApprenticeshipPaymentSummaryRequestData
        {
            Dob = summary.Dob!.Value,
            StartDate = summary.StartDate,
            EndDate = summary.EndDate,
            IsTransfer = summary.IsTransfer,
            Status = summary.Status,
            TotalCost = summary.TotalCost,
            TotalPaid = 220,
            Uln = summary.Uln,
            LastPaymentAmount = 120,
            LastPaymentDate = new DateOnly(2025, 11, 1),
            ProviderId = summary.ProviderId,
            ProviderOrder = summary.ProviderOrder!.Value,
            LearningType = summary.LearningType,
            ApprovalDate = summary.ApprovalDate,
            FirstApprovalDate = summary.FirstApprovalDate,
        }, options => options.Excluding(d => d.LastUpdatedDate));
        data.LastUpdatedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Test, MoqAutoData]
    public async Task Then_A_Zero_Payment_Is_Recorded_For_A_Summary_The_Latest_Period_End_Did_Not_Pay(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessAwaitingPaymentCommandHandler handler)
    {
        // Arrange
        var summary = CreateSummary(10);
        SetupPayments(financeClient, summary.ApprenticeshipId,
            CreatePayment(summary.ApprenticeshipId, 2025, 9, 100, new DateTime(2025, 10, 6)));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(new ProcessAwaitingPaymentCommand(AccountId, PaymentDate, [summary]), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.TotalPaid.Should().Be(100);
        data.LastPaymentAmount.Should().Be(0);
        data.LastPaymentDate.Should().Be(new DateOnly(2025, 11, 1));
    }

    [Test, MoqAutoData]
    public async Task Then_A_Zero_Already_Recorded_For_The_Latest_Period_End_Is_Checked_Again(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessAwaitingPaymentCommandHandler handler)
    {
        // Arrange
        var summary = CreateSummary(10);
        summary.LastPaymentDate = new DateOnly(2025, 11, 1);
        summary.LastPaymentAmount = 0;
        // The period end's payments have been imported since the zero was recorded
        SetupPayments(financeClient, summary.ApprenticeshipId,
            CreatePayment(summary.ApprenticeshipId, 2025, 10, 120, new DateTime(2025, 11, 6)));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(new ProcessAwaitingPaymentCommand(AccountId, PaymentDate, [summary]), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.LastPaymentAmount.Should().Be(120);
        data.LastPaymentDate.Should().Be(new DateOnly(2025, 11, 1));
    }

    [Test, MoqAutoData]
    public async Task Then_A_Summary_Is_Checked_For_A_Late_Completion_Payment_The_Month_After_Its_Schedule_Ends(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessAwaitingPaymentCommandHandler handler)
    {
        // Arrange
        // Ends in September, so the schedule's last payment is October and November is the extra month
        var summary = CreateSummary(10);
        summary.EndDate = new DateOnly(2025, 9, 30);
        SetupPayments(financeClient, summary.ApprenticeshipId,
            CreatePayment(summary.ApprenticeshipId, 2025, 9, 100, new DateTime(2025, 10, 6)),
            CreatePayment(summary.ApprenticeshipId, 2025, 10, 240, new DateTime(2025, 11, 6)));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(new ProcessAwaitingPaymentCommand(AccountId, PaymentDate, [summary]), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.LastPaymentAmount.Should().Be(240);
        data.LastPaymentDate.Should().Be(new DateOnly(2025, 11, 1));
    }

    [Test, MoqAutoData]
    public async Task Then_A_Summary_Missing_The_Month_After_Its_Schedule_Ends_Is_Not_Given_A_Zero(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessAwaitingPaymentCommandHandler handler)
    {
        // Arrange
        var summary = CreateSummary(10);
        summary.EndDate = new DateOnly(2025, 9, 30);
        SetupPayments(financeClient, summary.ApprenticeshipId,
            CreatePayment(summary.ApprenticeshipId, 2025, 9, 100, new DateTime(2025, 10, 6)));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(new ProcessAwaitingPaymentCommand(AccountId, PaymentDate, [summary]), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.LastPaymentAmount.Should().Be(100);
        data.LastPaymentDate.Should().Be(new DateOnly(2025, 10, 1));
    }

    [Test]
    [MoqInlineAutoData(true)]
    [MoqInlineAutoData(false)]
    public async Task Then_A_Summary_That_Has_Not_Started_Is_Checked_For_Early_Payments(
        bool hasEarlyPayment,
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessAwaitingPaymentCommandHandler handler)
    {
        // Arrange
        var summary = CreateSummary(10);
        summary.StartDate = new DateOnly(2025, 12, 1);
        summary.TotalPaid = 0;
        summary.LastPaymentDate = null;
        summary.LastPaymentAmount = null;
        SetupPayments(financeClient, summary.ApprenticeshipId,
            hasEarlyPayment ? [CreatePayment(summary.ApprenticeshipId, 2025, 10, 50, new DateTime(2025, 11, 6))] : []);
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(new ProcessAwaitingPaymentCommand(AccountId, PaymentDate, [summary]), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        if (hasEarlyPayment)
        {
            data.LastPaymentAmount.Should().Be(50);
            data.LastPaymentDate.Should().Be(new DateOnly(2025, 11, 1));
        }
        else
        {
            // No payment is due before it starts, so there is no zero to record
            data.LastPaymentAmount.Should().BeNull();
            data.LastPaymentDate.Should().BeNull();
        }
    }

    [Test, MoqAutoData]
    public async Task Then_A_Summary_That_Fails_To_Update_Is_Reported_As_A_Failed_Record(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessAwaitingPaymentCommandHandler handler)
    {
        // Arrange
        var failedSummary = CreateSummary(10);
        var updatedSummary = CreateSummary(20);
        financeClient
            .Setup(c => c.Get<List<GetApprenticeshipPaymentByAccountIdResponse>>(
                It.Is<GetApprenticeshipPaymentByAccountIdRequest>(r => r.ApprenticeshipId == failedSummary.ApprenticeshipId)))
            .ThrowsAsync(new InvalidOperationException("Payment lookup failed"));
        SetupPayments(financeClient, updatedSummary.ApprenticeshipId,
            CreatePayment(updatedSummary.ApprenticeshipId, 2025, 10, 120, new DateTime(2025, 11, 6)));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        var result = await handler.Handle(new ProcessAwaitingPaymentCommand(AccountId, PaymentDate, [failedSummary, updatedSummary]), CancellationToken.None);

        // Assert
        result.RecordsProcessed.Should().Be(2);
        result.FailedRecordsCount.Should().Be(1);
        result.FailedApprenticeshipIds.Should().BeEquivalentTo([failedSummary.ApprenticeshipId]);
        posted.Should().ContainSingle();
    }

    private static ApprenticeshipPaymentSummaryResponse CreateSummary(long apprenticeshipId) =>
        new()
        {
            ApprenticeshipId = apprenticeshipId,
            AccountId = AccountId,
            IsTransfer = true,
            Uln = 1234567890,
            Dob = new DateOnly(2000, 1, 1),
            Status = ApprenticeshipStatus.Live,
            TotalCost = 1200,
            TotalPaid = 100,
            StartDate = new DateOnly(2024, 1, 1),
            EndDate = new DateOnly(2026, 1, 1),
            ProviderId = 5,
            ProviderOrder = 2,
            ApprovalDate = new DateTime(2023, 12, 1),
            FirstApprovalDate = new DateOnly(2023, 6, 1),
            LearningType = LearningType.Apprenticeship,
            LastPaymentDate = new DateOnly(2025, 10, 1),
            LastPaymentAmount = 100,
        };

    private static void SetupPayments(
        Mock<IFinanceApiClient<FinanceApiConfiguration>> client,
        long apprenticeshipId,
        params GetApprenticeshipPaymentByAccountIdResponse[] payments)
    {
        client
            .Setup(c => c.Get<List<GetApprenticeshipPaymentByAccountIdResponse>>(
                It.Is<GetApprenticeshipPaymentByAccountIdRequest>(r => r.AccountId == AccountId && r.ApprenticeshipId == apprenticeshipId)))
            .ReturnsAsync(payments.ToList());
    }

    private static GetApprenticeshipPaymentByAccountIdResponse CreatePayment(
        long apprenticeshipId,
        int collectionPeriodYear,
        int collectionPeriodMonth,
        decimal amount,
        DateTime lastUpdatedDate) =>
        new()
        {
            ApprenticeshipId = apprenticeshipId,
            CollectionPeriodYear = collectionPeriodYear,
            CollectionPeriodMonth = collectionPeriodMonth,
            FundingSource = FundingSource.Levy,
            Amount = amount,
            LastUpdatedDate = lastUpdatedDate,
        };

    private static List<PutApprenticeshipPaymentSummaryRequest> CapturePutRequests(
        Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> client)
    {
        var requests = new List<PutApprenticeshipPaymentSummaryRequest>();
        client
            .Setup(c => c.PutWithResponseCode<ApprenticeshipPaymentSummaryResponse>(It.IsAny<PutApprenticeshipPaymentSummaryRequest>()))
            .Callback<IPutApiRequest>(r => requests.Add((PutApprenticeshipPaymentSummaryRequest)r))
            .ReturnsAsync(new ApiResponse<ApprenticeshipPaymentSummaryResponse>(
                new ApprenticeshipPaymentSummaryResponse(), HttpStatusCode.OK, string.Empty));
        return requests;
    }

    private static List<PutApprenticeshipPaymentSummaryRequestData> CapturePutSummaries(
        Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> client)
    {
        var posted = new List<PutApprenticeshipPaymentSummaryRequestData>();
        client
            .Setup(c => c.PutWithResponseCode<ApprenticeshipPaymentSummaryResponse>(It.IsAny<PutApprenticeshipPaymentSummaryRequest>()))
            .Callback<IPutApiRequest>(r => posted.Add((PutApprenticeshipPaymentSummaryRequestData)r.Data!))
            .ReturnsAsync(new ApiResponse<ApprenticeshipPaymentSummaryResponse>(
                new ApprenticeshipPaymentSummaryResponse(), HttpStatusCode.OK, string.Empty));
        return posted;
    }
}
