using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using AutoFixture;
using Microsoft.AspNetCore.Http.HttpResults;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Api.Controllers;
using SFA.DAS.Recruit.Api.Extensions;
using SFA.DAS.Recruit.Api.Models.Requests;
using SFA.DAS.Recruit.Api.Models.Responses;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Data.Models;
using SFA.DAS.Recruit.GraphQL;
using SFA.DAS.Recruit.GraphQL.RecruitInner.Mappers;
using StrawberryShake;
using VacancySortColumn = SFA.DAS.Recruit.Api.Models.Requests.VacancySortColumn;
using VacancyStatus = SFA.DAS.Recruit.Contracts.ApiResponses.VacancyStatus;

namespace SFA.DAS.Recruit.Api.UnitTests.Controllers.Vacancies;

[TestFixture]
public class WhenGettingProviderVacanciesListByStatus
{
    [Test]
    [MoqInlineAutoData(VacancyStatus.Draft)]
    [MoqInlineAutoData(VacancyStatus.Submitted)]
    [MoqInlineAutoData(VacancyStatus.Live)]
    [MoqInlineAutoData(VacancyStatus.Closed)]
    [MoqInlineAutoData(VacancyStatus.Referred)]
    [MoqInlineAutoData(VacancyStatus.Rejected)]
    [MoqInlineAutoData(VacancyStatus.Review)]
    [MoqInlineAutoData(VacancyStatus.Archived)]
    public async Task The_The_Gql_Query_Is_Built_Correctly(
        VacancyStatus status,
        int ukprn,
        IOperationResult<IGetPagedVacanciesListResult> vacanciesResult,
        VacancyListFilterParams filterParams,
        SortParams<VacancySortColumn> sortParams,
        Mock<IRecruitGqlClient> gqlClient,
        Mock<IRecruitApiClient> recruitApiClient,
        [Greedy] VacanciesController sut)
    {
        // arrange
        VacancyEntityFilterInput? capturedFilter = null;
        IReadOnlyList<VacancyEntitySortInput>? capturedSort = null;
        int? capturedSkip = null;
        int? capturedTake = null;
        gqlClient
            .Setup(x => x.GetPagedVacanciesList.ExecuteAsync(
                It.IsAny<VacancyEntityFilterInput?>(),
                It.IsAny<IReadOnlyList<VacancyEntitySortInput>?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback((VacancyEntityFilterInput? filter, IReadOnlyList<VacancyEntitySortInput>? sort, int? skip, int? take, CancellationToken _) =>
            {
                capturedFilter = filter;
                capturedSort = sort;
                capturedSkip = skip;
                capturedTake = take;
            })
            .ReturnsAsync(vacanciesResult);

        GqlTypeExtensions.TryMapToGqlStatuses(status, out var gqlStatus);

        // act
        await sut.GetProviderVacanciesListByStatus(
            gqlClient.Object,
            recruitApiClient.Object,
            ukprn,
            status,
            filterParams,
            sortParams,
            new PageParams { PageNumber = 1, PageSize = 10 },
            CancellationToken.None);

        // assert
        capturedFilter.Should().BeEquivalentTo(filterParams.Build(ukprn: ukprn, statuses: gqlStatus.ToList()));
        capturedSort.Should().BeEquivalentTo(sortParams.Build());
        capturedSkip.Should().Be(0);
        capturedTake.Should().Be(10);
    }
    
    [Test]
    [MoqInlineAutoData(VacancyStatus.Draft)]
    [MoqInlineAutoData(VacancyStatus.Submitted)]
    [MoqInlineAutoData(VacancyStatus.Live)]
    [MoqInlineAutoData(VacancyStatus.Closed)]
    [MoqInlineAutoData(VacancyStatus.Referred)]
    [MoqInlineAutoData(VacancyStatus.Rejected)]
    [MoqInlineAutoData(VacancyStatus.Review)]
    [MoqInlineAutoData(VacancyStatus.Archived)]
    public async Task Then_Gql_Errors_Are_Handled(
        VacancyStatus status,
        int ukprn,
        IOperationResult<IGetPagedVacanciesListResult> vacanciesResult,
        VacancyListFilterParams filterParams,
        SortParams<VacancySortColumn> sortParams,
        Mock<IRecruitGqlClient> gqlClient,
        Mock<IRecruitApiClient> recruitApiClient,
        [Greedy] VacanciesController sut)
    {
        // arrange
        gqlClient
            .Setup(x => x.GetPagedVacanciesList.ExecuteAsync(
                It.IsAny<VacancyEntityFilterInput?>(),
                It.IsAny<IReadOnlyList<VacancyEntitySortInput>?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(vacanciesResult);
        
        // act
        var result = await sut.GetProviderVacanciesListByStatus(
            gqlClient.Object,
            recruitApiClient.Object,
            ukprn,
            status,
            filterParams,
            sortParams,
            new PageParams
            {
                PageNumber = 1,
                PageSize = 10
            },
            CancellationToken.None) as ProblemHttpResult;

        // assert
        result.Should().NotBeNull();
    }

    [Test]
    [MoqInlineAutoData(VacancyStatus.Draft)]
    [MoqInlineAutoData(VacancyStatus.Submitted)]
    [MoqInlineAutoData(VacancyStatus.Live)]
    [MoqInlineAutoData(VacancyStatus.Closed)]
    [MoqInlineAutoData(VacancyStatus.Referred)]
    [MoqInlineAutoData(VacancyStatus.Rejected)]
    [MoqInlineAutoData(VacancyStatus.Review)]
    [MoqInlineAutoData(VacancyStatus.Archived)]
    public async Task Then_The_Vacancies_Are_Returned(
        VacancyStatus status,
        int ukprn,
        Mock<IOperationResult<IGetPagedVacanciesListResult>> vacanciesResult,
        DataResponse<Dictionary<long, ApplicationReviewsStats>> statsResult,
        VacancyListFilterParams filterParams,
        SortParams<VacancySortColumn> sortParams,
        Mock<IRecruitGqlClient> gqlClient,
        Mock<IRecruitApiClient> recruitApiClient,
        [Greedy] VacanciesController sut)
    {
        // arrange
        var f = new Fixture();
        var vacancies = f.CreateMany<FakeLiveVacancyItem>(3).ToList();
        vacanciesResult.Setup(x => x.Errors).Returns([]);
        vacanciesResult.Setup(x => x.Data!.PagedVacancies!.Items).Returns(vacancies);
        vacanciesResult.Setup(x => x.Data!.PagedVacancies!.TotalCount).Returns(vacancies.Count);

        gqlClient
            .Setup(x => x.GetPagedVacanciesList.ExecuteAsync(
                It.IsAny<VacancyEntityFilterInput?>(),
                It.IsAny<IReadOnlyList<VacancyEntitySortInput>?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(vacanciesResult.Object);

        var statsDict = vacancies.ToDictionary<FakeLiveVacancyItem?, long, ApplicationReviewsStats>(v => v!.VacancyReference!.Value, v => f.Create<ApplicationReviewsStats>());
        var statsDataResponse = new DataResponse<Dictionary<long, ApplicationReviewsStats>>(statsDict);

        recruitApiClient
            .Setup(x => x.GetWithResponseCode<DataResponse<Dictionary<long, ApplicationReviewsStats>>>(It.IsAny<GetProviderByUkprnVacanciesStatsApiRequest>()))
            .ReturnsAsync(new ApiResponse<DataResponse<Dictionary<long, ApplicationReviewsStats>>>(statsDataResponse, HttpStatusCode.OK, null));

        var expectedItems = vacancies.AssignStatsToVacancies(statsDict);

        // act
        var result = await sut.GetProviderVacanciesListByStatus(
            gqlClient.Object,
            recruitApiClient.Object,
            ukprn,
            status,
            filterParams,
            sortParams,
            new PageParams
            {
                PageNumber = 1,
                PageSize = 10
            },
            CancellationToken.None) as Ok<PagedDataResponse<IEnumerable<VacancyListItem>>>;

        // assert
        result.Should().NotBeNull();
        result.Value.Should().NotBeNull();
        result.Value.PageInfo.RequestedPageNumber.Should().Be(1);
        result.Value.PageInfo.RequestedPageSize.Should().Be(10);
        result.Value.PageInfo.TotalCount.Should().Be((uint)vacancies.Count);
        result.Value.Data.Should().BeEquivalentTo(expectedItems);
    }
}