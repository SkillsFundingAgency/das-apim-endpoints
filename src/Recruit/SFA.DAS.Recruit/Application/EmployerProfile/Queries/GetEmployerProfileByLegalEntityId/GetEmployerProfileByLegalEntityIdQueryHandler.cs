using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;

namespace SFA.DAS.Recruit.Application.EmployerProfile.Queries.GetEmployerProfileByLegalEntityId;

public class GetEmployerProfileByLegalEntityIdQueryHandler(IRecruitApiClient recruitApiClient)
    : IRequestHandler<GetEmployerProfileByLegalEntityIdQuery, GetEmployerProfileByLegalEntityIdQueryResult>
{
    public async Task<GetEmployerProfileByLegalEntityIdQueryResult> Handle(GetEmployerProfileByLegalEntityIdQuery request, CancellationToken cancellationToken)
    {
        var response = await recruitApiClient.Get<Contracts.ApiResponses.EmployerProfile>(new GetEmployerProfilesByAccountLegalEntityIdApiRequest(request.AccountLegalEntityId));
        
        return new GetEmployerProfileByLegalEntityIdQueryResult(EmployerProfile: response);
    }
}
