using System.Collections.Generic;

namespace SFA.DAS.Recruit.Application.VacancyReview.Queries.GetVacancyReviewsByVacancyReference;

public class GetVacancyReviewsByVacancyReferenceQueryResult
{
    public required List<Contracts.ApiResponses.VacancyReview> VacancyReviews { get; set; }
}
