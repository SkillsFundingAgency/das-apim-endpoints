using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAll;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAllChangeHistoryEmployer;
using SFA.DAS.Approvals.Enums;

namespace SFA.DAS.Approvals.Api.UnitTests.Controllers.ChangeHistory;

public class WhenGettingChangeHistoryForEmployer
{
    [Test, MoqAutoData]
    public async Task Then_Gets_ChangeHistory_For_Employer_From_Mediator(
       long accountId,
       int pageNumber,
       int pageItemCount,
       string sortField,
       bool reverseSort,
       string searchTerm,
       long selectedProviderUkprn,
       LearningChangeType selectedDecision,
       GetAllChangeHistoryForEmployerQueryResult mediatorResult,
       [Frozen] Mock<IMediator> mockMediator,
       [Greedy] ChangeHistoryController controller)
    {
        mockMediator
            .Setup(mediator => mediator.Send(
                It.Is<GetAllChangeHistoryForEmployerQuery>(q =>
                    q.AccountId == accountId &&
                    q.PageNumber == pageNumber &&
                    q.PageItemCount == pageItemCount &&
                    q.SortField == sortField &&
                    q.ReverseSort == reverseSort &&
                    q.SearchTerm == searchTerm &&
                    q.SelectedProviderUkprn == selectedProviderUkprn &&
                    q.SelectedDecision == selectedDecision),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(mediatorResult);

        var controllerResult = await controller.GetChangeHistoryForEmployer(accountId, pageNumber, pageItemCount, sortField, reverseSort, searchTerm, selectedProviderUkprn, selectedDecision) as ObjectResult;
        controllerResult.Should().NotBeNull();
        controllerResult.StatusCode.Should().Be((int)HttpStatusCode.OK);
        var model = controllerResult.Value as GetAllChangeHistoryForEmployerQueryResult;
        model.Should().NotBeNull();
        model.ChangeHistory.Count().Should().Be(mediatorResult.ChangeHistory.Count());
        model.ChangeHistory.Should().BeEquivalentTo(mediatorResult.ChangeHistory);
    }

    [Test, MoqAutoData]
    public async Task And_No_ChangeHistory_For_Employer_Then_ReturnsEmptyResult(
        long accountId,
        [Frozen] Mock<IMediator> mockMediator,
        [Greedy] ChangeHistoryController controller)
    {
        mockMediator
            .Setup(mediator => mediator.Send(
                It.Is<GetAllChangeHistoryForEmployerQuery>(q => q.AccountId == accountId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetAllChangeHistoryForEmployerQueryResult() { ChangeHistory = [] });

        var controllerResult = await controller.GetChangeHistoryForEmployer(accountId) as ObjectResult;
        var model = controllerResult.Value as GetAllChangeHistoryForEmployerQueryResult;
        model.ChangeHistory.Should().BeEmpty();
    }

    [Test, MoqAutoData]
    public async Task Then_Uses_Default_Paging_When_Not_Supplied(
        long accountId,
        [Frozen] Mock<IMediator> mockMediator,
        [Greedy] ChangeHistoryController controller)
    {
        mockMediator
            .Setup(mediator => mediator.Send(It.IsAny<GetAllChangeHistoryForEmployerQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetAllChangeHistoryForEmployerQueryResult());

        await controller.GetChangeHistoryForEmployer(accountId);

        mockMediator.Verify(mediator => mediator.Send(
            It.Is<GetAllChangeHistoryForEmployerQuery>(q =>
                q.AccountId == accountId &&
                q.PageNumber == 1 &&
                q.PageItemCount == 50 &&
                q.SortField == null &&
                !q.ReverseSort &&
                q.SearchTerm == null &&
                q.SelectedProviderUkprn == null &&
                q.SelectedDecision == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task And_Mediator_Throws_Then_Returns_BadRequest(
        long accountId,
        [Frozen] Mock<IMediator> mockMediator,
        [Greedy] ChangeHistoryController controller)
    {
        mockMediator
            .Setup(mediator => mediator.Send(It.IsAny<GetAllChangeHistoryForEmployerQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new System.Exception());

        var controllerResult = await controller.GetChangeHistoryForEmployer(accountId);

        controllerResult.Should().BeOfType<BadRequestResult>();
    }

    [Test, MoqAutoData]
    public async Task Then_Returns_Paging_Totals_And_Provider_Names_From_Mediator(
        long accountId,
        GetAllChangeHistoryForEmployerQueryResult mediatorResult,
        [Frozen] Mock<IMediator> mockMediator,
        [Greedy] ChangeHistoryController controller)
    {
        mockMediator
            .Setup(mediator => mediator.Send(It.IsAny<GetAllChangeHistoryForEmployerQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(mediatorResult);

        var controllerResult = await controller.GetChangeHistoryForEmployer(accountId) as ObjectResult;

        var model = controllerResult.Value as GetAllChangeHistoryForEmployerQueryResult;
        model.TotalNumberOfRecords.Should().Be(mediatorResult.TotalNumberOfRecords);
        model.TotalChangeHistory.Should().Be(mediatorResult.TotalChangeHistory);
        model.AvailableFrom.Should().Be(mediatorResult.AvailableFrom);
        model.PageNumber.Should().Be(mediatorResult.PageNumber);
        model.ChangeHistoryFiltersValue.Providers.Should().BeEquivalentTo(mediatorResult.ChangeHistoryFiltersValue.Providers);
    }
}
