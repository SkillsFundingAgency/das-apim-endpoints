using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAll;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAllChangeHistoryEmployer;
using SFA.DAS.Approvals.InnerApi.Requests;

namespace SFA.DAS.Approvals.Api.UnitTests.Controllers.ChangeHistory;

public class WhenGettingChangeHistoryForEmployer
{
    [Test, MoqAutoData]
    public async Task Then_Gets_ChangeHistory_For_Employer_From_Mediator(
       long accountId,
       GetAllChangeHistoryForEmployerRequest request,
       GetAllChangeHistoryForEmployerQueryResult mediatorResult,
       [Frozen] Mock<IMediator> mockMediator,
       [Greedy] ChangeHistoryController controller)
    {
        mockMediator
            .Setup(mediator => mediator.Send(
                It.Is<GetAllChangeHistoryForEmployerQuery>(q =>
                    q.AccountId == accountId &&
                    q.PageNumber == request.PageNumber &&
                    q.PageItemCount == request.PageItemCount &&
                    q.SortField == request.SortField &&
                    q.ReverseSort == request.ReverseSort &&
                    q.SearchTerm == request.SearchTerm &&
                    q.SelectedProvider == request.SelectedProvider &&
                    q.SelectedDecision == request.SelectedDecision),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(mediatorResult);

        var controllerResult = await controller.GetChangeHistoryForEmployer(accountId, request) as ObjectResult;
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
         GetAllChangeHistoryForEmployerRequest request,
        [Frozen] Mock<IMediator> mockMediator,
        [Greedy] ChangeHistoryController controller)
    {
        mockMediator
            .Setup(mediator => mediator.Send(
                It.Is<GetAllChangeHistoryForEmployerQuery>(q => q.AccountId == accountId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetAllChangeHistoryForEmployerQueryResult() { ChangeHistory = [] });

        var controllerResult = await controller.GetChangeHistoryForEmployer(accountId, request) as ObjectResult;
        var model = controllerResult.Value as GetAllChangeHistoryForEmployerQueryResult;
        model.ChangeHistory.Should().BeEmpty();
    }

    [Test, MoqAutoData]
    public async Task And_Mediator_Throws_Then_Returns_BadRequest(
        long accountId,
        GetAllChangeHistoryForEmployerRequest request,
        [Frozen] Mock<IMediator> mockMediator,
        [Greedy] ChangeHistoryController controller)
    {
        mockMediator
            .Setup(mediator => mediator.Send(It.IsAny<GetAllChangeHistoryForEmployerQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new System.Exception());

        var controllerResult = await controller.GetChangeHistoryForEmployer(accountId, request);

        controllerResult.Should().BeOfType<BadRequestResult>();
    }

    [Test, MoqAutoData]
    public async Task Then_Returns_Paging_Totals_And_Provider_Names_From_Mediator(
        long accountId,
        GetAllChangeHistoryForEmployerRequest request,
        GetAllChangeHistoryForEmployerQueryResult mediatorResult,
        [Frozen] Mock<IMediator> mockMediator,
        [Greedy] ChangeHistoryController controller)
    {
        mockMediator
            .Setup(mediator => mediator.Send(It.IsAny<GetAllChangeHistoryForEmployerQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(mediatorResult);

        var controllerResult = await controller.GetChangeHistoryForEmployer(accountId, request) as ObjectResult;

        var model = controllerResult.Value as GetAllChangeHistoryForEmployerQueryResult;
        model.TotalNumberOfRecords.Should().Be(mediatorResult.TotalNumberOfRecords);
        model.TotalChangeHistory.Should().Be(mediatorResult.TotalChangeHistory);
        model.PageNumber.Should().Be(mediatorResult.PageNumber);
        model.ChangeHistoryFiltersValue.ProviderNames.Should().BeEquivalentTo(mediatorResult.ChangeHistoryFiltersValue.ProviderNames);
    }
}