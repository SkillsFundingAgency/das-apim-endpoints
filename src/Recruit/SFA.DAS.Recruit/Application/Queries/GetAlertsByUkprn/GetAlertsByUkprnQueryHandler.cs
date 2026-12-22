using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetAlertsByUkprn;

public class GetAlertsByUkprnQueryHandler(IRecruitApiClient recruitApiClient) :
    IRequestHandler<GetAlertsByUkprnQuery, GetAlertsByUkprnQueryResult>
{
    public async Task<GetAlertsByUkprnQueryResult> Handle(GetAlertsByUkprnQuery request, CancellationToken cancellationToken)
    {
        var alertsResponse = await recruitApiClient.Get<ProviderAlertsModel>(new GetProviderByUkprnAlertsApiRequest(request.Ukprn, request.UserId));

        return GetAlertsByUkprnQueryResult.FromResponses(alertsResponse);
    }
}