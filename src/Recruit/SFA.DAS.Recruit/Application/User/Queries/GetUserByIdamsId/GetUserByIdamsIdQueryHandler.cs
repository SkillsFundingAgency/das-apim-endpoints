using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.InnerApi.Requests;
using SFA.DAS.Recruit.InnerApi.Responses;

namespace SFA.DAS.Recruit.Application.User.Queries.GetUserByIdamsId;

public class GetUserByIdamsIdQueryHandler(IRecruitApiClient apiClient) : IRequestHandler<GetUserByIdamsIdQuery, GetUserByIdamsIdQueryResult>
{
    public async Task<GetUserByIdamsIdQueryResult> Handle(GetUserByIdamsIdQuery request, CancellationToken cancellationToken)
    {
        var response = await apiClient.GetWithResponseCode<GetUserByIdamsIdResponse>(new GetUserByIdamsIdRequest(request.IdamsId));
        return response.StatusCode == HttpStatusCode.NotFound
            ? new GetUserByIdamsIdQueryResult(null)
            : new GetUserByIdamsIdQueryResult(response.Body);
    }
}