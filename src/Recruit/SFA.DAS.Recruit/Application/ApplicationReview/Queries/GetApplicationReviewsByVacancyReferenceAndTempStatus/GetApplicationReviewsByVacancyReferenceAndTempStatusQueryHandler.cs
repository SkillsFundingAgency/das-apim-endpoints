using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Extensions;
using SFA.DAS.Recruit.InnerApi.Requests;
using SFA.DAS.Recruit.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewsByVacancyReferenceAndTempStatus;

public class GetApplicationReviewsByVacancyReferenceAndTempStatusQueryHandler(
    IRecruitApiClient recruitApiClient,
    ICandidateApiClient<CandidateApiConfiguration> candidateApiClient) 
    : IRequestHandler<GetApplicationReviewsByVacancyReferenceAndTempStatusQuery, GetApplicationReviewsByVacancyReferenceAndTempStatusQueryResult>
{
    public async Task<GetApplicationReviewsByVacancyReferenceAndTempStatusQueryResult> Handle(GetApplicationReviewsByVacancyReferenceAndTempStatusQuery request, CancellationToken cancellationToken)
    {
        var recruitResponse = await recruitApiClient.Get<List<GetApplicationReviewResponse>>(new GetApplicationreviewsByVacancyReferenceTempStatusByStatusApiRequest(request.VacancyReference, request.Status));
        if (recruitResponse is not { Count: > 0 })
        {
            return new GetApplicationReviewsByVacancyReferenceAndTempStatusQueryResult([]);
        }

        var candidateResponse = await candidateApiClient.Get<GetApplicationsByVacancyReferenceApiResponse>(new GetApplicationsByVacancyReferenceApiRequest(request.VacancyReference));
        var applicationReviews = recruitResponse.Select(Domain.ApplicationReview.From).ToList();
        foreach (var applicationReview in applicationReviews)
        {
            applicationReview.Application = candidateResponse?.Applications?.Find(a => a.Id == applicationReview.ApplicationId);
        }

        return new GetApplicationReviewsByVacancyReferenceAndTempStatusQueryResult(applicationReviews);
    }
}
