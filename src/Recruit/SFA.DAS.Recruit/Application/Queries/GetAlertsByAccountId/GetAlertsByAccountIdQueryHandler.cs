using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetAlertsByAccountId;

public class GetAlertsByAccountIdQueryHandler(IRecruitApiClient recruitApiClient) :
    IRequestHandler<GetAlertsByAccountIdQuery, GetAlertsByAccountIdQueryResult>
{
    public async Task<GetAlertsByAccountIdQueryResult> Handle(GetAlertsByAccountIdQuery request, CancellationToken cancellationToken)
    {
        var alertsResponse = await recruitApiClient.Get<EmployerAlertsModel>(new GetEmployerByAccountIdAlertsApiRequest(request.AccountId, request.UserId));

        return GetAlertsByAccountIdQueryResult.FromResponses(alertsResponse);
    }
}