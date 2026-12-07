using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.InnerApi.Requests;
using SFA.DAS.Recruit.InnerApi.Responses;

namespace SFA.DAS.Recruit.Application.Queries.GetAlertsByUkprn;

public class GetAlertsByUkprnQueryHandler(IRecruitApiClient recruitApiClient) :
    IRequestHandler<GetAlertsByUkprnQuery, GetAlertsByUkprnQueryResult>
{
    public async Task<GetAlertsByUkprnQueryResult> Handle(GetAlertsByUkprnQuery request, CancellationToken cancellationToken)
    {
        var alertsResponse = await recruitApiClient.Get<GetProviderAlertsApiResponse>(
            new GetProviderAlertsApiRequest(request.Ukprn, request.UserId));

        return GetAlertsByUkprnQueryResult.FromResponses(alertsResponse);
    }
}