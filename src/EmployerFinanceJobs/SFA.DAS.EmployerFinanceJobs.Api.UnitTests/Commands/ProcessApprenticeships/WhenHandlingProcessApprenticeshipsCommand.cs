using AutoFixture.NUnit3;
using FluentAssertions;
using Moq;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;
using SFA.DAS.EmployerFinanceJobs.Commands.ProcessApprenticeships;
using SFA.DAS.EmployerFinanceJobs.Domain.Enums;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;
using System.Net;

namespace SFA.DAS.EmployerFinanceJobs.UnitTests.Commands.ProcessApprenticeships;

[TestFixture]
internal class WhenHandlingProcessApprenticeshipsCommand
{
    private const long AccountId = 12345;

    [Test, MoqAutoData]
    public async Task Then_A_Summary_Is_Put_For_Each_Apprenticeship_With_Its_Transfer_Flag(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        var transfer = CreateApprenticeship(2) with { IsTransfer = true };
        SetupPayment(financeClient, learner.Id);
        SetupPayment(financeClient, transfer.Id);
        SetupSuccessfulPut(fundingProjectionClient);

        // Act
        var result = await handler.Handle(CreateCommand([learner, transfer]), CancellationToken.None);

        // Assert
        result.RecordsProcessed.Should().Be(2);
        result.FailedRecordsCount.Should().Be(0);
        result.FailedApprenticeshipIds.Should().BeEmpty();
        fundingProjectionClient.Verify(c => c.PutWithResponseCode<ApprenticeshipPaymentSummaryResponse>(
            It.Is<PutApprenticeshipPaymentSummaryRequest>(r =>
                r.AccountId == AccountId &&
                r.ApprenticeshipId == learner.Id &&
                ((PutApprenticeshipPaymentSummaryRequestData)r.Data).IsTransfer == false)), Times.Once);
        fundingProjectionClient.Verify(c => c.PutWithResponseCode<ApprenticeshipPaymentSummaryResponse>(
            It.Is<PutApprenticeshipPaymentSummaryRequest>(r =>
                r.AccountId == AccountId &&
                r.ApprenticeshipId == transfer.Id &&
                ((PutApprenticeshipPaymentSummaryRequestData)r.Data).IsTransfer)), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_Maps_The_Apprenticeship_Details_Onto_The_Summary(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        SetupPayment(financeClient, learner.Id);
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(CreateCommand([learner], priorities: [new ProviderPaymentPriority(learner.ProviderId, 1)]), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.Uln.Should().Be(1234567890);
        data.Dob.Should().Be(new DateOnly(2000, 1, 1));
        data.StartDate.Should().Be(new DateOnly(2024, 1, 1));
        data.EndDate.Should().Be(new DateOnly(2026, 1, 1));
        data.Status.Should().Be(ApprenticeshipStatus.Live);
        data.TotalCost.Should().Be(1200);
        data.ProviderId.Should().Be(learner.ProviderId);
        data.ApprovalDate.Should().Be(learner.ApprovedOn);
        data.LearningType.Should().Be(learner.LearningType);
    }

    [Test, MoqAutoData]
    public async Task Then_A_Frozen_Apprenticeship_Is_Sent_As_Paused(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1) with { FreezedDate = new DateTime(2025, 6, 1) };
        SetupPayment(financeClient, learner.Id);
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(CreateCommand([learner], priorities: [new ProviderPaymentPriority(learner.ProviderId, 1)]), CancellationToken.None);

        // Assert
        posted.Should().ContainSingle().Which.Status.Should().Be(ApprenticeshipStatus.Paused);
    }

    [Test, MoqAutoData]
    public async Task Then_Maps_Provider_Order_From_Provider_Payments_Priority(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        SetupPayment(financeClient, learner.Id);
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(CreateCommand([learner], priorities: [new ProviderPaymentPriority(learner.ProviderId, 3)]), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.ProviderOrder.Should().Be(3);
        data.FirstApprovalDate.Should().BeNull();
        commitmentsClient.Verify(c => c.Get<GetCommittedLearnersCostByAccountIdResponse>(It.IsAny<GetCommittedLearnersCostByAccountIdRequest>()), Times.Never);
    }

    [Test, MoqAutoData]
    public async Task Then_The_First_Approval_Date_Is_Looked_Up_When_The_Provider_Has_No_Priority(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Frozen] Mock<ICacheStorageService> cacheStorageService,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        SetupPayment(financeClient, learner.Id);
        var posted = CapturePutSummaries(fundingProjectionClient);
        cacheStorageService
            .Setup(c => c.RetrieveFromCache<GetCommittedLearnersCostByAccountIdResponse>(It.IsAny<string>()))
            .ReturnsAsync((GetCommittedLearnersCostByAccountIdResponse)null!);
        commitmentsClient
            .Setup(c => c.Get<GetCommittedLearnersCostByAccountIdResponse>(It.Is<GetCommittedLearnersCostByAccountIdRequest>(r =>
                r.AccountId == AccountId &&
                r.ProviderId == learner.ProviderId &&
                r.SortField == "AgreedOn" &&
                r.ReverseSort == true)))
            .ReturnsAsync(new GetCommittedLearnersCostByAccountIdResponse
            {
                Apprenticeships = [new GetCommittedLearnersCostByAccountIdResponse.ApprenticeshipDetailsResponse { ApprovedOn = new DateTime(2023, 6, 1) }]
            });

        // Act
        await handler.Handle(CreateCommand([learner]), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.ProviderOrder.Should().Be(0);
        data.FirstApprovalDate.Should().Be(new DateOnly(2023, 6, 1));
        cacheStorageService.Verify(c => c.SaveToCache(
            $"GetFirstApprovedDate_{AccountId}_{learner.ProviderId}",
            It.IsAny<GetCommittedLearnersCostByAccountIdResponse>(),
            TimeSpan.FromDays(365)), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_Maps_Total_Paid_And_Last_Payment_From_All_Payments(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        SetupPayments(financeClient, learner.Id,
            CreatePayment(learner.Id, 2025, 1, 100, new DateTime(2025, 2, 1)),
            CreatePayment(learner.Id, 2025, 3, 150, new DateTime(2025, 4, 1)),
            // Late correction for an earlier period should not be treated as the last payment
            CreatePayment(learner.Id, 2024, 12, 50, new DateTime(2025, 6, 1)));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        var result = await handler.Handle(CreateCommand([learner]), CancellationToken.None);

        // Assert
        result.FailedRecordsCount.Should().Be(0);
        var data = posted.Should().ContainSingle().Subject;
        data.TotalCost.Should().Be(learner.TotalAgreedPrice);
        data.TotalPaid.Should().Be(300);
        data.LastPaymentAmount.Should().Be(150);
        // Collection period March lands in the account in April
        data.LastPaymentDate.Should().Be(new DateOnly(2025, 4, 1));
        data.LastUpdatedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Test, MoqAutoData]
    public async Task Then_Sums_All_Payments_In_The_Last_Collection_Period(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        SetupPayments(financeClient, learner.Id,
            CreatePayment(learner.Id, 2025, 2, 100, new DateTime(2025, 3, 1)),
            CreatePayment(learner.Id, 2025, 3, 150, new DateTime(2025, 4, 1)),
            CreatePayment(learner.Id, 2025, 3, 175, new DateTime(2025, 4, 2)));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(CreateCommand([learner]), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.TotalPaid.Should().Be(425);
        data.LastPaymentAmount.Should().Be(325);
        // Collection period March lands in the account in April
        data.LastPaymentDate.Should().Be(new DateOnly(2025, 4, 1));
    }

    [Test, MoqAutoData]
    public async Task Then_Every_Funding_Source_Except_Fully_Funded_Sfa_Counts_Towards_The_Payments(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        SetupPayments(financeClient, learner.Id,
            CreatePayment(learner.Id, 2025, 2, 100, new DateTime(2025, 3, 1), FundingSource.Levy),
            CreatePayment(learner.Id, 2025, 3, 100, new DateTime(2025, 4, 1), FundingSource.Levy),
            CreatePayment(learner.Id, 2025, 3, 95, new DateTime(2025, 4, 1), FundingSource.CoInvestedSfa),
            CreatePayment(learner.Id, 2025, 3, 5, new DateTime(2025, 4, 1), FundingSource.CoInvestedEmployer),
            CreatePayment(learner.Id, 2025, 3, 50, new DateTime(2025, 4, 1), FundingSource.LevyTransfer),
            CreatePayment(learner.Id, 2025, 3, 1000, new DateTime(2025, 4, 1), FundingSource.FullyFundedSfa));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(CreateCommand([learner]), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.TotalPaid.Should().Be(350);
        data.LastPaymentAmount.Should().Be(250);
    }

    [Test, MoqAutoData]
    public async Task Then_Only_Fully_Funded_Sfa_Payments_Are_Treated_As_No_Payments(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        SetupPayments(financeClient, learner.Id,
            CreatePayment(learner.Id, 2025, 3, 1000, new DateTime(2025, 4, 1), FundingSource.FullyFundedSfa));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(CreateCommand([learner]), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.TotalPaid.Should().Be(0);
        data.LastPaymentAmount.Should().BeNull();
        data.LastPaymentDate.Should().BeNull();
    }

    [Test, MoqAutoData]
    public async Task Then_A_December_Collection_Period_Is_Paid_In_January_Of_The_Next_Year(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        SetupPayments(financeClient, learner.Id,
            CreatePayment(learner.Id, 2025, 12, 100, new DateTime(2026, 1, 6)));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(CreateCommand([learner]), CancellationToken.None);

        // Assert
        posted.Should().ContainSingle().Which.LastPaymentDate.Should().Be(new DateOnly(2026, 1, 1));
    }

    [Test]
    [MoqInlineAutoData(true)]
    [MoqInlineAutoData(false)]
    public async Task Then_Puts_Summary_With_No_Payment_Details_When_No_Payments_Exist(
        bool financeReturnsNull,
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        financeClient
            .Setup(c => c.Get<List<GetApprenticeshipPaymentByAccountIdResponse>>(It.IsAny<GetApprenticeshipPaymentByAccountIdRequest>()))
            .ReturnsAsync(financeReturnsNull ? null! : []);
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        var result = await handler.Handle(CreateCommand([learner]), CancellationToken.None);

        // Assert
        result.RecordsProcessed.Should().Be(1);
        result.FailedRecordsCount.Should().Be(0);
        var data = posted.Should().ContainSingle().Subject;
        data.TotalCost.Should().Be(learner.TotalAgreedPrice);
        data.TotalPaid.Should().Be(0);
        data.LastPaymentAmount.Should().BeNull();
        data.LastPaymentDate.Should().BeNull();
        data.LastUpdatedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Test]
    [MoqInlineAutoData(0, 2025)]
    [MoqInlineAutoData(13, 2025)]
    [MoqInlineAutoData(1, 0)]
    public async Task Then_Puts_Summary_With_Null_LastPaymentDate_When_Collection_Period_Is_Invalid(
        int collectionPeriodMonth,
        int collectionPeriodYear,
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        SetupPayments(financeClient, learner.Id,
            CreatePayment(learner.Id, collectionPeriodYear, collectionPeriodMonth, 100, new DateTime(2025, 1, 1)));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        var result = await handler.Handle(CreateCommand([learner]), CancellationToken.None);

        // Assert
        result.FailedRecordsCount.Should().Be(0);
        var data = posted.Should().ContainSingle().Subject;
        data.LastPaymentDate.Should().BeNull();
        data.LastPaymentAmount.Should().Be(100);
        data.TotalPaid.Should().Be(100);
    }

    [Test, MoqAutoData]
    public async Task Then_Reports_Failed_Records_And_Continues_When_One_Apprenticeship_Fails(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var successfulApprenticeship = CreateApprenticeship(1);
        var failedApprenticeship = CreateApprenticeship(2);
        SetupPayment(financeClient, successfulApprenticeship.Id);
        financeClient
            .Setup(c => c.Get<List<GetApprenticeshipPaymentByAccountIdResponse>>(
                It.Is<GetApprenticeshipPaymentByAccountIdRequest>(r => r.ApprenticeshipId == failedApprenticeship.Id)))
            .ThrowsAsync(new InvalidOperationException("Payment lookup failed"));
        SetupSuccessfulPut(fundingProjectionClient);

        // Act
        var result = await handler.Handle(CreateCommand([successfulApprenticeship, failedApprenticeship]), CancellationToken.None);

        // Assert
        result.RecordsProcessed.Should().Be(2);
        result.FailedRecordsCount.Should().Be(1);
        result.FailedApprenticeshipIds.Should().BeEquivalentTo([failedApprenticeship.Id]);
        fundingProjectionClient.Verify(c => c.PutWithResponseCode<ApprenticeshipPaymentSummaryResponse>(It.IsAny<PutApprenticeshipPaymentSummaryRequest>()), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_A_Summary_The_Funding_Projection_Api_Rejects_Is_Reported_As_Failed(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        SetupPayment(financeClient, learner.Id);
        fundingProjectionClient
            .Setup(c => c.PutWithResponseCode<ApprenticeshipPaymentSummaryResponse>(It.IsAny<PutApprenticeshipPaymentSummaryRequest>()))
            .ReturnsAsync(new ApiResponse<ApprenticeshipPaymentSummaryResponse>(null!, HttpStatusCode.InternalServerError, "error"));

        // Act
        var result = await handler.Handle(CreateCommand([learner]), CancellationToken.None);

        // Assert
        result.FailedRecordsCount.Should().Be(1);
        result.FailedApprenticeshipIds.Should().BeEquivalentTo([learner.Id]);
    }

    [Test, MoqAutoData]
    public async Task Then_A_Zero_Payment_Is_Recorded_When_The_Latest_Period_End_Did_Not_Pay_A_Learner(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        SetupPayments(financeClient, learner.Id,
            CreatePayment(learner.Id, 2025, 8, 100, new DateTime(2025, 9, 6)),
            CreatePayment(learner.Id, 2025, 9, 100, new DateTime(2025, 10, 6)));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        // The October period end pays in November
        await handler.Handle(CreateCommand([learner], new DateOnly(2025, 11, 1)), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.TotalPaid.Should().Be(200);
        data.LastPaymentAmount.Should().Be(0);
        data.LastPaymentDate.Should().Be(new DateOnly(2025, 11, 1));
    }

    [Test, MoqAutoData]
    public async Task Then_The_Payment_Is_Recorded_When_The_Latest_Period_End_Paid_A_Learner(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1);
        SetupPayments(financeClient, learner.Id,
            CreatePayment(learner.Id, 2025, 9, 100, new DateTime(2025, 10, 6)),
            CreatePayment(learner.Id, 2025, 10, 120, new DateTime(2025, 11, 6)));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(CreateCommand([learner], new DateOnly(2025, 11, 1)), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.TotalPaid.Should().Be(220);
        data.LastPaymentAmount.Should().Be(120);
        data.LastPaymentDate.Should().Be(new DateOnly(2025, 11, 1));
    }

    [Test]
    [MoqInlineAutoData("2025-11-15", "2027-01-01", 1200, "starts after the period end, so its first payment is not due yet")]
    [MoqInlineAutoData("2024-01-01", "2025-09-15", 1200, "ended before the period end's payment month")]
    [MoqInlineAutoData("2024-01-01", "2026-01-01", 100, "has been paid in full")]
    public async Task Then_No_Zero_Payment_Is_Recorded_When_The_Learner_Was_Not_Due_A_Payment(
        string startDate,
        string endDate,
        int totalAgreedPrice,
        string because,
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] ProcessApprenticeshipsCommandHandler handler)
    {
        // Arrange
        var learner = CreateApprenticeship(1) with
        {
            StartDate = DateTime.Parse(startDate),
            EndDate = DateTime.Parse(endDate),
            TotalAgreedPrice = totalAgreedPrice
        };
        SetupPayments(financeClient, learner.Id,
            CreatePayment(learner.Id, 2025, 7, 100, new DateTime(2025, 8, 6)));
        var posted = CapturePutSummaries(fundingProjectionClient);

        // Act
        await handler.Handle(CreateCommand([learner], new DateOnly(2025, 11, 1)), CancellationToken.None);

        // Assert
        var data = posted.Should().ContainSingle().Subject;
        data.LastPaymentAmount.Should().Be(100, because);
        data.LastPaymentDate.Should().Be(new DateOnly(2025, 8, 1), because);
    }

    private static ProcessApprenticeshipsCommand CreateCommand(
        List<ImportLearnersApprenticeship> apprenticeships,
        DateOnly? periodEndPaymentDate = null,
        List<ProviderPaymentPriority>? priorities = null) =>
        new(AccountId, periodEndPaymentDate, priorities ?? [], apprenticeships);

    private static ImportLearnersApprenticeship CreateApprenticeship(long id) =>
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
            TotalAgreedPrice = 1200,
            FreezedDate = null
        };

    private static void SetupPayment(Mock<IFinanceApiClient<FinanceApiConfiguration>> client, long apprenticeshipId) =>
        SetupPayments(client, apprenticeshipId, CreatePayment(apprenticeshipId, 2025, 1, 100, new DateTime(2025, 1, 1)));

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
        DateTime lastUpdatedDate,
        FundingSource fundingSource = FundingSource.Levy) =>
        new()
        {
            ApprenticeshipId = apprenticeshipId,
            CollectionPeriodYear = collectionPeriodYear,
            CollectionPeriodMonth = collectionPeriodMonth,
            FundingSource = fundingSource,
            Amount = amount,
            LastUpdatedDate = lastUpdatedDate,
        };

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

    private static void SetupSuccessfulPut(Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> client) =>
        client
            .Setup(c => c.PutWithResponseCode<ApprenticeshipPaymentSummaryResponse>(It.IsAny<PutApprenticeshipPaymentSummaryRequest>()))
            .ReturnsAsync(new ApiResponse<ApprenticeshipPaymentSummaryResponse>(
                new ApprenticeshipPaymentSummaryResponse(), HttpStatusCode.OK, string.Empty));
}
