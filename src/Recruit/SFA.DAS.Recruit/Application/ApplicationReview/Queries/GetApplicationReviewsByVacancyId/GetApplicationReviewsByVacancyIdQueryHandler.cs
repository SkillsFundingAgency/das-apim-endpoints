using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Extensions;

namespace SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewsByVacancyId;

public sealed class GetApplicationReviewsByVacancyIdQueryHandler(IRecruitApiClient recruitApiClient) 
    : IRequestHandler<GetApplicationReviewsByVacancyIdQuery, GetApplicationReviewsByVacancyIdQueryResult>
{
    public async Task<GetApplicationReviewsByVacancyIdQueryResult> Handle(GetApplicationReviewsByVacancyIdQuery request, CancellationToken cancellationToken)
    {
        var recruitApiResponse = await recruitApiClient.Get<List<GetApplicationReviewResponse>>(new GetVacanciesByidByVacancyIdApplicationreviewsApiRequest(request.VacancyId, []));
        if (recruitApiResponse is not { Count: > 0 })
        {
            return new GetApplicationReviewsByVacancyIdQueryResult([]);    
        }
        
        var applicationReviews = recruitApiResponse.Select(Domain.ApplicationReview.From).ToList();
        return new GetApplicationReviewsByVacancyIdQueryResult(applicationReviews);
    }
}
