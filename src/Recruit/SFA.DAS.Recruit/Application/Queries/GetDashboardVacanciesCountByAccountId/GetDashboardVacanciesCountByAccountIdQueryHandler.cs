using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetDashboardVacanciesCountByAccountId;

public class GetDashboardVacanciesCountByAccountIdQueryHandler(IRecruitApiClient recruitApiClient)
    : IRequestHandler<GetDashboardVacanciesCountByAccountIdQuery, GetDashboardVacanciesCountByAccountIdQueryResult>
{
    public async Task<GetDashboardVacanciesCountByAccountIdQueryResult> Handle(GetDashboardVacanciesCountByAccountIdQuery request, CancellationToken cancellationToken)
    {
        var response = await recruitApiClient.Get<VacancyDashboardResponse>(
            new GetEmployerByAccountIdApplicationreviewsDashboardVacanciesApiRequest(request.AccountId,
                request.PageNumber,
                request.PageSize,
                request.SortColumn,
                request.IsAscending,
                request.Status));

        return GetDashboardVacanciesCountByAccountIdQueryResult.From(response);
    }
}