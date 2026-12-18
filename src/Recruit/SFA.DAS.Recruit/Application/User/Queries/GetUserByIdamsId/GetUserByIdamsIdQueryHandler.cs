using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.User.Queries.GetUserByIdamsId;

public class GetUserByIdamsIdQueryHandler(IRecruitApiClient apiClient) : IRequestHandler<GetUserByIdamsIdQuery, GetUserByIdamsIdQueryResult>
{
    public async Task<GetUserByIdamsIdQueryResult> Handle(GetUserByIdamsIdQuery request, CancellationToken cancellationToken)
    {
        var response = await apiClient.GetWithResponseCode<RecruitUser>(new GetUserByIdamsByIdamsApiRequest(request.IdamsId));
        return response.StatusCode == HttpStatusCode.NotFound
            ? new GetUserByIdamsIdQueryResult(null)
            : new GetUserByIdamsIdQueryResult(response.Body);
    }
}