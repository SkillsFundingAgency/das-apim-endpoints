using System;
using MediatR;

namespace SFA.DAS.Recruit.Application.VacancyReview.Commands.UpsertVacancyReview;

public class UpsertVacancyReviewCommand : IRequest
{
    public Guid Id { get; set; }
    public Contracts.ApiResponses.VacancyReview VacancyReview { get; set; }
}