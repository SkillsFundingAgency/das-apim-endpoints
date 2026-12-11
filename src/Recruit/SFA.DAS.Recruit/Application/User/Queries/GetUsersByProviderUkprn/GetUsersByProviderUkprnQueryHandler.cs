using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.User.Queries.GetUsersByProviderUkprn;

public class GetUsersByProviderUkprnQueryHandler(IRecruitApiClient apiClient) : IRequestHandler<GetUsersByProviderUkprnQuery, GetUsersByProviderUkprnQueryResult>
{
    public async Task<GetUsersByProviderUkprnQueryResult> Handle(GetUsersByProviderUkprnQuery request, CancellationToken cancellationToken)
    {
        var response = await apiClient.GetWithResponseCode<List<RecruitUser>>(new GetUserByUkprnByUkprnApiRequest(request.Ukprn, null));
        return response.StatusCode == HttpStatusCode.NotFound
            ? new GetUsersByProviderUkprnQueryResult(null)
            : new GetUsersByProviderUkprnQueryResult(response.Body);
    }
}