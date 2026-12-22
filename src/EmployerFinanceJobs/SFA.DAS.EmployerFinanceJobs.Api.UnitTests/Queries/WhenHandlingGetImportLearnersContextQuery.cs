using AutoFixture.NUnit3;
using FluentAssertions;
using Moq;
using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.EmployerFinanceJobs.Queries.GetImportLearnersContext;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.EmployerFinanceJobs.UnitTests.Queries;

[TestFixture]
internal class WhenHandlingGetImportLearnersContextQuery
{
    private const long AccountId = 12345;

    [Test, MoqAutoData]
    public async Task Then_The_Payment_Date_Is_The_Month_After_The_Latest_Period_End(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Greedy] GetImportLearnersContextQueryHandler handler)
    {
        // Arrange
        SetupPeriodEnds(financeClient, (2025, 9), (2025, 12), (2025, 10));

        // Act
        var result = await handler.Handle(new GetImportLearnersContextQuery(AccountId), CancellationToken.None);

        // Assert
        // The December period end pays in January of the next year
        result.PeriodEndPaymentDate.Should().Be(new DateOnly(2026, 1, 1));
    }

    [Test, MoqAutoData]
    public async Task Then_Invalid_Period_Ends_Are_Ignored(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Greedy] GetImportLearnersContextQueryHandler handler)
    {
        // Arrange
        SetupPeriodEnds(financeClient, (2025, 10), (2025, 13), (0, 1));

        // Act
        var result = await handler.Handle(new GetImportLearnersContextQuery(AccountId), CancellationToken.None);

        // Assert
        result.PeriodEndPaymentDate.Should().Be(new DateOnly(2025, 11, 1));
    }

    [Test]
    [MoqInlineAutoData(true)]
    [MoqInlineAutoData(false)]
    public async Task Then_There_Is_No_Payment_Date_When_There_Is_No_Period_End(
        bool financeReturnsNull,
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Greedy] GetImportLearnersContextQueryHandler handler)
    {
        // Arrange
        financeClient
            .Setup(c => c.Get<List<GetPeriodEndResponse>>(It.IsAny<GetPeriodEndsRequest>()))
            .ReturnsAsync(financeReturnsNull ? null! : []);

        // Act
        var result = await handler.Handle(new GetImportLearnersContextQuery(AccountId), CancellationToken.None);

        // Assert
        result.PeriodEndPaymentDate.Should().BeNull();
    }

    [Test, MoqAutoData]
    public async Task Then_The_Accounts_Provider_Payment_Priorities_Are_Returned(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Greedy] GetImportLearnersContextQueryHandler handler)
    {
        // Arrange
        SetupPeriodEnds(financeClient);
        commitmentsClient
            .Setup(c => c.Get<GetProviderPaymentsPriorityResponse>(It.Is<GetProviderPaymentsPriorityRequest>(r => r.AccountId == AccountId)))
            .ReturnsAsync(new GetProviderPaymentsPriorityResponse
            {
                ProviderPaymentPriorities =
                [
                    new GetProviderPaymentsPriorityResponse.ProviderPaymentPriorityItem { ProviderId = 10, PriorityOrder = 1, ProviderName = "A" },
                    new GetProviderPaymentsPriorityResponse.ProviderPaymentPriorityItem { ProviderId = 20, PriorityOrder = 2, ProviderName = "B" },
                ]
            });

        // Act
        var result = await handler.Handle(new GetImportLearnersContextQuery(AccountId), CancellationToken.None);

        // Assert
        result.ProviderPaymentPriorities.Should().BeEquivalentTo(new List<ProviderPaymentPriority>
        {
            new(10, 1),
            new(20, 2),
        });
    }

    [Test, MoqAutoData]
    public async Task Then_No_Priorities_Are_Returned_When_The_Account_Has_None(
        [Frozen] Mock<IFinanceApiClient<FinanceApiConfiguration>> financeClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> commitmentsClient,
        [Greedy] GetImportLearnersContextQueryHandler handler)
    {
        // Arrange
        SetupPeriodEnds(financeClient);
        commitmentsClient
            .Setup(c => c.Get<GetProviderPaymentsPriorityResponse>(It.IsAny<GetProviderPaymentsPriorityRequest>()))
            .ReturnsAsync((GetProviderPaymentsPriorityResponse)null!);

        // Act
        var result = await handler.Handle(new GetImportLearnersContextQuery(AccountId), CancellationToken.None);

        // Assert
        result.ProviderPaymentPriorities.Should().BeEmpty();
    }

    private static void SetupPeriodEnds(
        Mock<IFinanceApiClient<FinanceApiConfiguration>> client,
        params (int Year, int Month)[] calendarPeriods) =>
        client
            .Setup(c => c.Get<List<GetPeriodEndResponse>>(It.IsAny<GetPeriodEndsRequest>()))
            .ReturnsAsync(calendarPeriods
                .Select(p => new GetPeriodEndResponse { CalendarPeriodYear = p.Year, CalendarPeriodMonth = p.Month })
                .ToList());
}
