using System.Threading;
using System.Threading.Tasks;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAll;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAllChangeHistoryEmployer;
using SFA.DAS.Approvals.Enums;
using SFA.DAS.Approvals.InnerApi.CommitmentsV2Api.Requests;
using SFA.DAS.Approvals.InnerApi.CommitmentsV2Api.Responses;
using SFA.DAS.Approvals.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Approvals.UnitTests.Application.ChangeHistory.Queries;

public class WhenGettingAllChangeHistoryForEmployer
{
    [Test, MoqAutoData]
    public async Task Then_Gets_ChangeHistory_For_Employer(
           GetAllChangeHistoryForEmployerQuery query,
           GetAllChangeHistoryForEmployerResponse response,
           [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> mockClient,
           GetAllChangeHistoryForEmployerQueryHandler handler)
    {
        mockClient
              .Setup(client => client.Get<GetAllChangeHistoryForEmployerResponse>(It.Is<GetAllChangeHistoryForEmployerRequest>(q => q.AccountId == query.AccountId)))
              .ReturnsAsync(response);
        var result = await handler.Handle(query, CancellationToken.None);

        result.ChangeHistory.Should().BeEquivalentTo(response.ChangeHistory);
    }

    [Test, MoqAutoData]
    public async Task Then_Gets_No_ChangeHistory_For_Employer_When_None_Exist(
           GetAllChangeHistoryForEmployerQuery query,
           GetAllChangeHistoryForEmployerResponse response,
           [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> mockClient,
           GetAllChangeHistoryForEmployerQueryHandler handler)
    {
        mockClient
              .Setup(client => client.Get<GetAllChangeHistoryForEmployerResponse>(It.Is<GetAllChangeHistoryForEmployerRequest>(q => q.AccountId == query.AccountId)))
              .ReturnsAsync((GetAllChangeHistoryForEmployerResponse)null);
        var result = await handler.Handle(query, CancellationToken.None);

        result.ChangeHistory.Should().BeEmpty();
    }

    [Test, MoqAutoData]
    public async Task Then_Gets_Paging_And_Filter_Values_For_Employer(
           GetAllChangeHistoryForEmployerQuery query,
           GetAllChangeHistoryForEmployerResponse response,
           [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> mockClient,
           GetAllChangeHistoryForEmployerQueryHandler handler)
    {
        mockClient
              .Setup(client => client.Get<GetAllChangeHistoryForEmployerResponse>(It.Is<GetAllChangeHistoryForEmployerRequest>(q => q.AccountId == query.AccountId)))
              .ReturnsAsync(response);

        var result = await handler.Handle(query, CancellationToken.None);

        result.TotalNumberOfRecords.Should().Be(response.TotalNumberOfRecords);
        result.TotalChangeHistory.Should().Be(response.TotalChangeHistory);
        result.AvailableFrom.Should().Be(response.AvailableFrom);
        result.PageNumber.Should().Be(response.PageNumber);
        result.ChangeHistoryFiltersValue.Providers.Should().BeEquivalentTo(response.ChangeHistoryFiltersValue.Providers);
    }

    [Test, MoqAutoData]
    public async Task Then_Maps_Provider_Ukprn_And_Name(
           GetAllChangeHistoryForEmployerQuery query,
           GetAllChangeHistoryForEmployerResponse response,
           [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> mockClient,
           GetAllChangeHistoryForEmployerQueryHandler handler)
    {
        response.ChangeHistoryFiltersValue = new GetAllChangeHistoryForEmployerFilterValuesResponse
        {
            Providers = [new ChangeHistoryProvider { Ukprn = 10000001, Name = "Provider A" }, new ChangeHistoryProvider { Ukprn = 10000002, Name = "Provider B" }]
        };
        mockClient
              .Setup(client => client.Get<GetAllChangeHistoryForEmployerResponse>(It.IsAny<GetAllChangeHistoryForEmployerRequest>()))
              .ReturnsAsync(response);

        var result = await handler.Handle(query, CancellationToken.None);

        result.ChangeHistoryFiltersValue.Providers.Should().BeEquivalentTo(new[]
        {
            new { Ukprn = 10000001L, Name = "Provider A" },
            new { Ukprn = 10000002L, Name = "Provider B" }
        }, options => options.WithStrictOrdering());
    }

    [Test, MoqAutoData]
    public async Task Then_Returns_Default_Paging_And_Filter_Values_When_Response_Is_Null(
           GetAllChangeHistoryForEmployerQuery query,
           [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> mockClient,
           GetAllChangeHistoryForEmployerQueryHandler handler)
    {
        mockClient
              .Setup(client => client.Get<GetAllChangeHistoryForEmployerResponse>(It.IsAny<GetAllChangeHistoryForEmployerRequest>()))
              .ReturnsAsync((GetAllChangeHistoryForEmployerResponse)null);

        var result = await handler.Handle(query, CancellationToken.None);

        result.TotalNumberOfRecords.Should().Be(0);
        result.TotalChangeHistory.Should().Be(0);
        result.AvailableFrom.Should().BeNull();
        result.PageNumber.Should().Be(query.PageNumber);
        result.ChangeHistoryFiltersValue.Should().NotBeNull();
        result.ChangeHistoryFiltersValue.Providers.Should().BeEmpty();
    }

    [Test, MoqAutoData]
    public async Task Then_Returns_Empty_Collections_When_Response_Collections_Are_Null(
           GetAllChangeHistoryForEmployerQuery query,
           GetAllChangeHistoryForEmployerResponse response,
           [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> mockClient,
           GetAllChangeHistoryForEmployerQueryHandler handler)
    {
        response.ChangeHistory = null;
        response.ChangeHistoryFiltersValue = null;
        mockClient
              .Setup(client => client.Get<GetAllChangeHistoryForEmployerResponse>(It.IsAny<GetAllChangeHistoryForEmployerRequest>()))
              .ReturnsAsync(response);

        var result = await handler.Handle(query, CancellationToken.None);

        result.ChangeHistory.Should().BeEmpty();
        result.ChangeHistoryFiltersValue.Providers.Should().BeEmpty();
        result.TotalNumberOfRecords.Should().Be(response.TotalNumberOfRecords);
    }

    [Test, MoqAutoData]
    public async Task Then_Handles_Null_AvailableFrom_And_Empty_Providers(
           GetAllChangeHistoryForEmployerQuery query,
           GetAllChangeHistoryForEmployerResponse response,
           [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> mockClient,
           GetAllChangeHistoryForEmployerQueryHandler handler)
    {
        response.AvailableFrom = null;
        response.ChangeHistoryFiltersValue = new GetAllChangeHistoryForEmployerFilterValuesResponse { Providers = [] };
        mockClient
              .Setup(client => client.Get<GetAllChangeHistoryForEmployerResponse>(It.IsAny<GetAllChangeHistoryForEmployerRequest>()))
              .ReturnsAsync(response);

        var result = await handler.Handle(query, CancellationToken.None);

        result.AvailableFrom.Should().BeNull();
        result.ChangeHistoryFiltersValue.Providers.Should().BeEmpty();
    }

    [Test, MoqAutoData]
    public async Task Then_Uses_PageNumber_Returned_By_Commitments(
           GetAllChangeHistoryForEmployerQuery query,
           GetAllChangeHistoryForEmployerResponse response,
           [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> mockClient,
           GetAllChangeHistoryForEmployerQueryHandler handler)
    {
        query.PageNumber = 10;
        response.PageNumber = 4;
        mockClient
              .Setup(client => client.Get<GetAllChangeHistoryForEmployerResponse>(It.IsAny<GetAllChangeHistoryForEmployerRequest>()))
              .ReturnsAsync(response);

        var result = await handler.Handle(query, CancellationToken.None);

        result.PageNumber.Should().Be(4);
    }

    [Test, MoqAutoData]
    public async Task Then_Passes_Paging_Sorting_And_Filters_To_Commitments(
           GetAllChangeHistoryForEmployerQuery query,
           GetAllChangeHistoryForEmployerResponse response,
           [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> mockClient,
           GetAllChangeHistoryForEmployerQueryHandler handler)
    {
        mockClient
              .Setup(client => client.Get<GetAllChangeHistoryForEmployerResponse>(It.IsAny<GetAllChangeHistoryForEmployerRequest>()))
              .ReturnsAsync(response);

        await handler.Handle(query, CancellationToken.None);

        mockClient.Verify(client => client.Get<GetAllChangeHistoryForEmployerResponse>(It.Is<GetAllChangeHistoryForEmployerRequest>(r =>
            r.AccountId == query.AccountId &&
            r.PageNumber == query.PageNumber &&
            r.PageItemCount == query.PageItemCount &&
            r.SortField == query.SortField &&
            r.ReverseSort == query.ReverseSort &&
            r.SearchTerm == query.SearchTerm &&
            r.SelectedProviderUkprn == query.SelectedProviderUkprn &&
            r.SelectedDecision == query.SelectedDecision)), Times.Once);
    }

    [Test]
    public void Then_Builds_Request_Url_With_All_Paging_Sorting_And_Filter_Values()
    {
        var query = new GetAllChangeHistoryForEmployerQuery
        {
            PageNumber = 2,
            PageItemCount = 50,
            SortField = "AppliedDate",
            ReverseSort = true,
            SearchTerm = "smith",
            SelectedProviderUkprn = 10000001,
            SelectedDecision = LearningChangeType.EmployerRejected
        };

        var request = new GetAllChangeHistoryForEmployerRequest(123, query);

        request.GetUrl.Should().Be("api/change-history/employer/123/change-history?pageNumber=2&pageItemCount=50&sortField=AppliedDate&reverseSort=true&searchTerm=smith&selectedProviderUkprn=10000001&selectedDecision=EmployerRejected");
            }

            [Test]
            public void Then_Omits_SelectedProviderUkprn_When_Not_Set()
            {
                var request = new GetAllChangeHistoryForEmployerRequest(123, new GetAllChangeHistoryForEmployerQuery
                {
                    PageNumber = 1,
                    PageItemCount = 50,
                    SelectedProviderUkprn = null
                });

                request.GetUrl.Should().Be("api/change-history/employer/123/change-history?pageNumber=1&pageItemCount=50");
    }

    [Test]
    public void Then_Builds_Request_Url_Without_Query_String_When_No_Values_Set()
    {
        var request = new GetAllChangeHistoryForEmployerRequest(123, new GetAllChangeHistoryForEmployerQuery());

        request.GetUrl.Should().Be("api/change-history/employer/123/change-history");
    }

    [Test]
    public void Then_Omits_Paging_When_PageNumber_Or_PageItemCount_Are_Zero()
    {
        var request = new GetAllChangeHistoryForEmployerRequest(123, new GetAllChangeHistoryForEmployerQuery
        {
            PageNumber = 0,
            PageItemCount = 0,
            SearchTerm = "smith"
        });

        request.GetUrl.Should().Be("api/change-history/employer/123/change-history?searchTerm=smith");
    }
}