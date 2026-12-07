using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Extensions;

namespace SFA.DAS.Recruit.Application.VacancyReview.Queries.GetVacancyReviewsByFilter;

public class GetVacancyReviewsByFilterQueryHandler(IRecruitApiClient recruitApiClient)
    : IRequestHandler<GetVacancyReviewsByFilterQuery, GetVacancyReviewsByFilterQueryResult>
{
    public async Task<GetVacancyReviewsByFilterQueryResult> Handle(GetVacancyReviewsByFilterQuery request, CancellationToken cancellationToken)
    {
        var response = await recruitApiClient.GetWithResponseCode<List<Contracts.ApiResponses.VacancyReview>>(
            new GetVacancyreviewsApiRequest(
                request.Status?.Select(x => x.ToEnum<ReviewStatus>()).ToList(),
                request.ExpiredAssignationDateTime
            )
        );

        return new GetVacancyReviewsByFilterQueryResult
        {
            VacancyReviews = response.StatusCode == HttpStatusCode.NotFound || response.Body == null
                ? []
                : response.Body
        };
    }
}