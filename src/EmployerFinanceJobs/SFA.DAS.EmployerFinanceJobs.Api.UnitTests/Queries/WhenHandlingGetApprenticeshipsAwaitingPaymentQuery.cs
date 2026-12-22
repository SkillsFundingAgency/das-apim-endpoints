using AutoFixture.NUnit3;
using FluentAssertions;
using Moq;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.EmployerFinanceJobs.Queries.GetApprenticeshipsAwaitingPayment;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.EmployerFinanceJobs.UnitTests.Queries;

[TestFixture]
internal class WhenHandlingGetApprenticeshipsAwaitingPaymentQuery
{
    private const long AccountId = 12345;

    [Test, MoqAutoData]
    public async Task Then_The_Summaries_Awaiting_The_Payment_Are_Requested_And_Returned(
        List<ApprenticeshipPaymentSummaryResponse> summaries,
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] GetApprenticeshipsAwaitingPaymentQueryHandler handler)
    {
        // Arrange
        fundingProjectionClient
            .Setup(c => c.Get<List<ApprenticeshipPaymentSummaryResponse>>(It.Is<GetApprenticeshipPaymentSummariesRequest>(r =>
                r.AccountId == AccountId &&
                r.GetUrl == $"api/employer/{AccountId}/apprenticeship-payment-summary?awaitingPaymentFor=2025-11-01")))
            .ReturnsAsync(summaries);

        // Act
        var result = await handler.Handle(new GetApprenticeshipsAwaitingPaymentQuery(AccountId, new DateOnly(2025, 11, 1)), CancellationToken.None);

        // Assert
        result.Should().BeEquivalentTo(summaries);
    }

    [Test, MoqAutoData]
    public async Task Then_An_Empty_List_Is_Returned_When_The_Api_Returns_Nothing(
        [Frozen] Mock<IFundingProjectionApiClient<FundingProjectionApiConfiguration>> fundingProjectionClient,
        [Greedy] GetApprenticeshipsAwaitingPaymentQueryHandler handler)
    {
        // Arrange
        fundingProjectionClient
            .Setup(c => c.Get<List<ApprenticeshipPaymentSummaryResponse>>(It.IsAny<GetApprenticeshipPaymentSummariesRequest>()))
            .ReturnsAsync((List<ApprenticeshipPaymentSummaryResponse>)null!);

        // Act
        var result = await handler.Handle(new GetApprenticeshipsAwaitingPaymentQuery(AccountId, new DateOnly(2025, 11, 1)), CancellationToken.None);

        // Assert
        result.Should().BeEmpty();
    }
}
