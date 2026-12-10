using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetApplicationReviewsCountByAccountId;

public class GetApplicationReviewsCountByAccountIdQueryHandler(
    IRecruitApiClient recruitApiClient) 
    : IRequestHandler<GetApplicationReviewsCountByAccountIdQuery, GetApplicationReviewsCountByAccountIdQueryResult>
{
    public async Task<GetApplicationReviewsCountByAccountIdQueryResult> Handle(GetApplicationReviewsCountByAccountIdQuery request, CancellationToken cancellationToken)
    {
        var response = await recruitApiClient.PostWithResponseCode<List<long>, List<ApplicationReviewsStats>>(
            new PostEmployerByAccountIdApplicationreviewsCountApiRequest
            {
                AccountId = request.AccountId,
                ApplicationSharedFilteringStatus = request.ApplicationSharedFilteringStatus,
                Data = request.VacancyReferences,
            });

        return new GetApplicationReviewsCountByAccountIdQueryResult
        {
            ApplicationReviewStatsList = response.Body ?? []
        };
    }
}