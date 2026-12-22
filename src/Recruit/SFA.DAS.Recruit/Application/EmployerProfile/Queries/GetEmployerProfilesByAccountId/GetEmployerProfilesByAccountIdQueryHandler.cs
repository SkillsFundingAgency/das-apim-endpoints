using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;

namespace SFA.DAS.Recruit.Application.EmployerProfile.Queries.GetEmployerProfilesByAccountId;

public class GetEmployerProfilesByAccountIdQueryHandler(IRecruitApiClient recruitApiClient) 
    : IRequestHandler<GetEmployerProfilesByAccountIdQuery, GetEmployerProfilesByAccountIdQueryResult>
{
    public async Task<GetEmployerProfilesByAccountIdQueryResult> Handle(GetEmployerProfilesByAccountIdQuery request, CancellationToken cancellationToken)
    {
        var response = await recruitApiClient.Get<List<Contracts.ApiResponses.EmployerProfile>>(new GetEmployerByAccountIdProfilesApiRequest(request.AccountId));
        return new GetEmployerProfilesByAccountIdQueryResult
        {
            EmployerProfiles = response ?? []
        };
    }
}