using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Extensions;

namespace SFA.DAS.Recruit.Application.VacancyReview.Queries.GetVacancyReviewsByVacancyReference;

public class GetVacancyReviewsByVacancyReferenceQueryHandler(IRecruitApiClient recruitApiClient)
    : IRequestHandler<GetVacancyReviewsByVacancyReferenceQuery, GetVacancyReviewsByVacancyReferenceQueryResult>
{
    public async Task<GetVacancyReviewsByVacancyReferenceQueryResult> Handle(GetVacancyReviewsByVacancyReferenceQuery query, CancellationToken cancellationToken)
    {
        var status = query.Status is null ? null : new List<ReviewStatus> { query.Status.ToEnum<ReviewStatus>() };
        var request = new GetVacanciesByVacancyReferenceReviewsApiRequest(
            $"{query.VacancyReference}",
            status,
            query.ManualOutcome?.Select(x => x.ToEnum<ManualQaOutcome>()).ToList(),
            query.IncludeNoStatus);
        var response = await recruitApiClient.GetWithResponseCode<List<Contracts.ApiResponses.VacancyReview>>(request);

        return new GetVacancyReviewsByVacancyReferenceQueryResult
        {
            VacancyReviews = response.StatusCode == HttpStatusCode.NotFound || response.Body == null
                ? []
                : response.Body
        };
    }
}