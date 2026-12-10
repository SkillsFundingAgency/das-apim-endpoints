using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetVacanciesByAccountId;

public class GetVacanciesByAccountIdQueryHandler(IRecruitApiClient recruitApiClient)
    : IRequestHandler<GetVacanciesByAccountIdQuery, GetVacanciesByAccountIdQueryResult>
{
    public async Task<GetVacanciesByAccountIdQueryResult> Handle(GetVacanciesByAccountIdQuery request, CancellationToken cancellationToken)
    {
        var vacanciesResponse = await recruitApiClient.Get<PagedResponseOfVacancySummary>(
            new GetAccountsByAccountIdVacanciesApiRequest(request.AccountId,
                request.Page,
                request.PageSize,
                request.SortOrder,
                request.SortColumn,
                request.FilterBy,
                request.SearchTerm));
        return GetVacanciesByAccountIdQueryResult.FromResponses(vacanciesResponse);
    }
}