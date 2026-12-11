using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.User.Queries.GetUserByEmail;

public class GetUserByEmailQueryHandler(IRecruitApiClient apiClient) : IRequestHandler<GetUserByEmailQuery, GetUserByEmailQueryResult>
{
    public async Task<GetUserByEmailQueryResult> Handle(GetUserByEmailQuery request, CancellationToken cancellationToken)
    {
        var response = await apiClient.PostWithResponseCode<RecruitUser>(
            new PostUserByEmailApiRequest(
                new GetUserRequest
                {
                    Email = request.Email,
                    UserType = request.UserType
                })
            );
        
        return response.StatusCode == HttpStatusCode.NotFound
            ? new GetUserByEmailQueryResult(null)
            : new GetUserByEmailQueryResult(response.Body);
    }
}