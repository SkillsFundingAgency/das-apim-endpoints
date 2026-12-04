using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.Application.VacancyReview.Queries.GetVacancyReview;

public class GetVacancyReviewQueryHandler(IRecruitApiClient<RecruitApiConfiguration> recruitApiClient) : IRequestHandler<GetVacancyReviewQuery, GetVacancyReviewQueryResult>
{
    public async Task<GetVacancyReviewQueryResult> Handle(GetVacancyReviewQuery request, CancellationToken cancellationToken)
    {
        var result = await recruitApiClient.GetWithResponseCode<Contracts.ApiResponses.VacancyReview>(new GetVacancyreviewsByIdApiRequest(request.Id));
        return new GetVacancyReviewQueryResult
        {
            VacancyReview = result.StatusCode == HttpStatusCode.NotFound
                ? null
                : result.Body
        };
    }
}