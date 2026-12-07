using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.InnerApi.Requests;

namespace SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewsByVacancyId;

public sealed class GetApplicationReviewsByVacancyIdQueryHandler(IRecruitApiClient recruitApiClient) 
    : IRequestHandler<GetApplicationReviewsByVacancyIdQuery, GetApplicationReviewsByVacancyIdQueryResult>
{
    public async Task<GetApplicationReviewsByVacancyIdQueryResult> Handle(GetApplicationReviewsByVacancyIdQuery request, CancellationToken cancellationToken)
    {
        var recruitApiResponse = await recruitApiClient.Get<List<Domain.ApplicationReview>>(
            new GetApplicationReviewsByVacancyIdApiRequest(request.VacancyId));

        if (recruitApiResponse != null)
        {
            return new GetApplicationReviewsByVacancyIdQueryResult(recruitApiResponse);
        }

        return new GetApplicationReviewsByVacancyIdQueryResult([]);
    }
}
