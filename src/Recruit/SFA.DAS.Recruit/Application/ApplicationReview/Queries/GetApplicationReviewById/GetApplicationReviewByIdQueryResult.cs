using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewById;

public record GetApplicationReviewByIdQueryResult
{
    public GetApplicationReviewResponse ApplicationReview { get; init; }
}