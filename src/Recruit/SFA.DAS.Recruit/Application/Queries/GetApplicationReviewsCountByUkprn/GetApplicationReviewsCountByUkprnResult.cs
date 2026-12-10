using System.Collections.Generic;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetApplicationReviewsCountByUkprn
{
    public record GetApplicationReviewsCountByUkprnResult
    {
        public List<ApplicationReviewsStats> ApplicationReviewStatsList { get; init; } = [];
    }
}
