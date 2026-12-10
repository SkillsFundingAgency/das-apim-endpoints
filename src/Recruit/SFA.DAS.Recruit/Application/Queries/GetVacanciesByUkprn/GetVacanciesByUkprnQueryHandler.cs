using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetVacanciesByUkprn;

public class GetVacanciesByUkprnQueryHandler(IRecruitApiClient recruitApiClient)
    : IRequestHandler<GetVacanciesByUkprnQuery, GetVacanciesByUkprnQueryResult>
{
    public async Task<GetVacanciesByUkprnQueryResult> Handle(GetVacanciesByUkprnQuery request, CancellationToken cancellationToken)
    {
        var vacanciesResponse = await recruitApiClient.Get<PagedResponseOfVacancySummary>(
            new GetProviderByUkprnVacanciesApiRequest(request.Ukprn,
                request.Page,
                request.PageSize,
                request.SortOrder,
                request.SortColumn,
                request.FilterBy,
                request.SearchTerm));
        return GetVacanciesByUkprnQueryResult.FromResponses(vacanciesResponse);
    }
}