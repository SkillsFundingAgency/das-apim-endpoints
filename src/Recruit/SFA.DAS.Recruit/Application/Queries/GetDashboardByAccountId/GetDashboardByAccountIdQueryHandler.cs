using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetDashboardByAccountId;

public class GetDashboardByAccountIdQueryHandler(IRecruitApiClient recruitApiClient) 
    : IRequestHandler<GetDashboardByAccountIdQuery, GetDashboardByAccountIdQueryResult>
{
    public async Task<GetDashboardByAccountIdQueryResult> Handle(GetDashboardByAccountIdQuery request, CancellationToken cancellationToken)
    {
        var dashboardCount = await recruitApiClient.Get<EmployerDashboardModel>(new GetEmployerByAccountIdApplicationreviewsDashboardApiRequest(request.AccountId));
        return GetDashboardByAccountIdQueryResult.FromResponses(dashboardCount);
    }
}