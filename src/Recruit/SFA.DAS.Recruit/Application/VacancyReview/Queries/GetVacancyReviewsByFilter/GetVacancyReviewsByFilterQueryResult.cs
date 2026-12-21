using System.Collections.Generic;

namespace SFA.DAS.Recruit.Application.VacancyReview.Queries.GetVacancyReviewsByFilter;

public class GetVacancyReviewsByFilterQueryResult
{
    public required List<Contracts.ApiResponses.VacancyReview> VacancyReviews { get; set; }
}
