using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SFA.DAS.EmployerFinanceJobs.Api.Controllers;
using SFA.DAS.EmployerFinanceJobs.Api.Models.Requests;
using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;
using SFA.DAS.EmployerFinanceJobs.Commands.ProcessApprenticeships;
using SFA.DAS.EmployerFinanceJobs.Commands.ProcessAwaitingPayment;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.EmployerFinanceJobs.Queries.GetApprenticeshipsAwaitingPayment;
using SFA.DAS.EmployerFinanceJobs.Queries.GetCommittedApprenticeships;
using SFA.DAS.EmployerFinanceJobs.Queries.GetImportLearnersContext;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.EmployerFinanceJobs.UnitTests.Controllers;

[TestFixture]
internal class ApprenticeshipControllerTests
{
    [Test, MoqAutoData]
    public async Task GetImportLearnersContext_Sends_Query_And_Returns_Result(
        long accountId,
        GetImportLearnersContextResult expectedResult,
        Mock<IMediator> mediator)
    {
        // Arrange
        mediator
            .Setup(x => x.Send(It.Is<GetImportLearnersContextQuery>(q => q.AccountId == accountId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        // Act
        var result = await CreateController(mediator).GetImportLearnersContext(accountId);

        // Assert
        result.Should().BeOfType<Ok<GetImportLearnersContextResult>>().Which.Value.Should().BeSameAs(expectedResult);
    }

    [Test, MoqAutoData]
    public async Task GetCommittedApprenticeships_Sends_Query_And_Returns_Result(
        long accountId,
        DateTime lastSuccessfulImportDate,
        GetCommittedApprenticeshipsResult expectedResult,
        Mock<IMediator> mediator)
    {
        // Arrange
        mediator
            .Setup(x => x.Send(It.Is<GetCommittedApprenticeshipsQuery>(q =>
                q.AccountId == accountId &&
                q.IsTransferOut &&
                q.LastSuccessfulImportDate == lastSuccessfulImportDate &&
                q.PageNumber == 2 &&
                q.PageSize == 100), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        // Act
        var result = await CreateController(mediator).GetCommittedApprenticeships(accountId, true, lastSuccessfulImportDate, 2, 100);

        // Assert
        result.Should().BeOfType<Ok<GetCommittedApprenticeshipsResult>>().Which.Value.Should().BeSameAs(expectedResult);
    }

    [Test, MoqAutoData]
    public async Task ProcessApprenticeships_Sends_Command_And_Returns_Result(
        PostProcessApprenticeshipsRequest request,
        ImportLearnersBatchResult expectedResult,
        Mock<IMediator> mediator)
    {
        // Arrange
        mediator
            .Setup(x => x.Send(It.Is<ProcessApprenticeshipsCommand>(c =>
                c.AccountId == request.AccountId &&
                c.PeriodEndPaymentDate == request.PeriodEndPaymentDate &&
                c.ProviderPaymentPriorities == request.ProviderPaymentPriorities &&
                c.Apprenticeships == request.Apprenticeships), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        // Act
        var result = await CreateController(mediator).ProcessApprenticeships(request);

        // Assert
        result.Should().BeOfType<Ok<ImportLearnersBatchResult>>().Which.Value.Should().BeSameAs(expectedResult);
    }

    [Test, MoqAutoData]
    public async Task GetApprenticeshipsAwaitingPayment_Sends_Query_And_Returns_Result(
        long accountId,
        List<ApprenticeshipPaymentSummaryResponse> expectedResult,
        Mock<IMediator> mediator)
    {
        // Arrange
        var paymentDate = new DateOnly(2025, 11, 1);
        mediator
            .Setup(x => x.Send(It.Is<GetApprenticeshipsAwaitingPaymentQuery>(q =>
                q.AccountId == accountId && q.PaymentDate == paymentDate), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        // Act
        var result = await CreateController(mediator).GetApprenticeshipsAwaitingPayment(accountId, paymentDate);

        // Assert
        result.Should().BeOfType<Ok<List<ApprenticeshipPaymentSummaryResponse>>>().Which.Value.Should().BeSameAs(expectedResult);
    }

    [Test, MoqAutoData]
    public async Task ProcessAwaitingPayment_Sends_Command_And_Returns_Result(
        PostProcessAwaitingPaymentRequest request,
        ImportLearnersBatchResult expectedResult,
        Mock<IMediator> mediator)
    {
        // Arrange
        mediator
            .Setup(x => x.Send(It.Is<ProcessAwaitingPaymentCommand>(c =>
                c.AccountId == request.AccountId &&
                c.PaymentDate == request.PaymentDate &&
                c.Summaries == request.Summaries), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        // Act
        var result = await CreateController(mediator).ProcessAwaitingPayment(request);

        // Assert
        result.Should().BeOfType<Ok<ImportLearnersBatchResult>>().Which.Value.Should().BeSameAs(expectedResult);
    }

    private static ApprenticeshipController CreateController(Mock<IMediator> mediator) =>
        new(NullLogger<ApprenticeshipController>.Instance, mediator.Object);
}
