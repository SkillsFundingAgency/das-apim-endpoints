using MediatR;

namespace SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewsByVacancyReferenceAndTempStatus;

public record GetApplicationReviewsByVacancyReferenceAndTempStatusQuery(
    long VacancyReference,
    Contracts.ApiResponses.ApplicationReviewStatus Status) 
    : IRequest<GetApplicationReviewsByVacancyReferenceAndTempStatusQueryResult>;