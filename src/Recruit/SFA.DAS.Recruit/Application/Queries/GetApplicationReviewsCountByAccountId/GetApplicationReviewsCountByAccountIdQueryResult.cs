using System.Collections.Generic;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetApplicationReviewsCountByAccountId
{
    public record GetApplicationReviewsCountByAccountIdQueryResult
    {
        public List<ApplicationReviewsStats> ApplicationReviewStatsList { get; init; } = [];
    }
}
