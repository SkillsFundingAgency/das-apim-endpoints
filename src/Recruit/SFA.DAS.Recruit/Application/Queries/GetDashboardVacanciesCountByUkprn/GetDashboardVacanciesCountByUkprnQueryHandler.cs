using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.Application.Queries.GetDashboardVacanciesCountByUkprn;

public class GetDashboardVacanciesCountByUkprnQueryHandler(IRecruitApiClient<RecruitApiConfiguration> recruitApiClient)
    : IRequestHandler<GetDashboardVacanciesCountByUkprnQuery, GetDashboardVacanciesCountByUkprnQueryResult>
{
    public async Task<GetDashboardVacanciesCountByUkprnQueryResult> Handle(GetDashboardVacanciesCountByUkprnQuery request, CancellationToken cancellationToken)
    {
        var response = await recruitApiClient.Get<VacancyDashboardResponse>(
            new GetProviderByUkprnApplicationreviewsDashboardVacanciesApiRequest(request.Ukprn,
                request.PageNumber,
                request.PageSize,
                request.SortColumn,
                request.IsAscending,
                request.Status));

        return GetDashboardVacanciesCountByUkprnQueryResult.From(response);
    }
}