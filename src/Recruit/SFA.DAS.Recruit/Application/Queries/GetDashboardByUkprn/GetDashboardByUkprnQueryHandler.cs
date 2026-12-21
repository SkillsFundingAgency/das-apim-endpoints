using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetDashboardByUkprn;

public class GetDashboardByUkprnQueryHandler(IRecruitApiClient recruitApiClient) 
    : IRequestHandler<GetDashboardByUkprnQuery, GetDashboardByUkprnQueryResult>
{
    public async Task<GetDashboardByUkprnQueryResult> Handle(GetDashboardByUkprnQuery request, CancellationToken cancellationToken)
    {
        var dashboardCount = await recruitApiClient.Get<ProviderDashboardModel>(new GetProviderByUkprnApplicationreviewsDashboardApiRequest(request.Ukprn));
        return GetDashboardByUkprnQueryResult.FromResponses(dashboardCount);
    }
}