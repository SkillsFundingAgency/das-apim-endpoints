using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetApplicationReviewsCountByUkprn;

public class GetApplicationReviewsCountByUkprnQueryHandler(
    IRecruitApiClient recruitApiClient) 
    : IRequestHandler<GetApplicationReviewsCountByUkprnQuery, GetApplicationReviewsCountByUkprnResult>
{
    public async Task<GetApplicationReviewsCountByUkprnResult> Handle(GetApplicationReviewsCountByUkprnQuery request, CancellationToken cancellationToken)
    {
        var response = await recruitApiClient.PostWithResponseCode<List<long>, List<ApplicationReviewsStats>>(
            new PostProviderByUkprnApplicationreviewsCountApiRequest
            {
                Ukprn = request.Ukprn,
                Data = request.VacancyReferences
            });

        return new GetApplicationReviewsCountByUkprnResult
        {
            ApplicationReviewStatsList = response.Body ?? []
        };
    }
}