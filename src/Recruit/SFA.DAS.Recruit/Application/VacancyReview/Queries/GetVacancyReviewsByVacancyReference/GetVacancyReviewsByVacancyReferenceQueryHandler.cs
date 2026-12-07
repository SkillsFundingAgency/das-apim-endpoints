using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Extensions;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.Application.VacancyReview.Queries.GetVacancyReviewsByVacancyReference;

public class GetVacancyReviewsByVacancyReferenceQueryHandler(IRecruitApiClient<RecruitApiConfiguration> recruitApiClient)
    : IRequestHandler<GetVacancyReviewsByVacancyReferenceQuery, GetVacancyReviewsByVacancyReferenceQueryResult>
{
    public async Task<GetVacancyReviewsByVacancyReferenceQueryResult> Handle(GetVacancyReviewsByVacancyReferenceQuery request, CancellationToken cancellationToken)
    {
        var status = request.Status is null ? null : new List<ReviewStatus> { request.Status.ToEnum<ReviewStatus>() };
        var response = await recruitApiClient.GetWithResponseCode<List<Contracts.ApiResponses.VacancyReview>>(
            new GetVacanciesByVacancyReferenceReviewsApiRequest($"{request.VacancyReference}", status, request.ManualOutcome, request.IncludeNoStatus));

        return new GetVacancyReviewsByVacancyReferenceQueryResult
        {
            VacancyReviews = response.StatusCode == HttpStatusCode.NotFound || response.Body == null
                ? []
                : response.Body
        };
    }
}