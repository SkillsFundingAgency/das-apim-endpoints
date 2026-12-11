using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.User.Queries.GetUsersByEmployerAccountId;

public class GetUsersByEmployerAccountIdQueryHandler(IRecruitApiClient apiClient) : IRequestHandler<GetUsersByEmployerAccountIdQuery, GetUsersByEmployerAccountIdQueryResult>
{
    public async Task<GetUsersByEmployerAccountIdQueryResult> Handle(GetUsersByEmployerAccountIdQuery request, CancellationToken cancellationToken)
    {
        var response = await apiClient.GetWithResponseCode<List<RecruitUser>>(new GetUserByEmployeraccountidByEmployerAccountIdApiRequest(request.EmployerAccountId, null));
        return response.StatusCode == HttpStatusCode.NotFound
            ? new GetUsersByEmployerAccountIdQueryResult(null)
            : new GetUsersByEmployerAccountIdQueryResult(response.Body);
    }
}