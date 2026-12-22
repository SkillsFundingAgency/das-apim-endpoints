using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Extensions;

public static class ApplicationReviewExtensions
{
    extension(Domain.ApplicationReview)
    {
        public static Domain.ApplicationReview From(GetApplicationReviewResponse source)
        {
            return new Domain.ApplicationReview
            {
                AccountId = source.AccountId,
                AccountLegalEntityId = source.AccountLegalEntityId,
                AdditionalQuestion1 = source.AdditionalQuestion1,
                AdditionalQuestion2 = source.AdditionalQuestion2,
                Application = null,
                ApplicationId = source.ApplicationId,
                CandidateFeedback = source.CandidateFeedback,
                CandidateId = source.CandidateId,
                CreatedDate = source.CreatedDate,
                DateSharedWithEmployer = source.DateSharedWithEmployer,
                EmployerFeedback = source.EmployerFeedback,
                HasEverBeenEmployerInterviewing = source.HasEverBeenEmployerInterviewing,
                Id = source.Id,
                LegacyApplicationId = source.LegacyApplicationId,
                ReviewedDate = source.ReviewedDate,
                Status = source.Status.ToString(),
                StatusUpdatedDate = source.StatusUpdatedDate,
                SubmittedDate = source.SubmittedDate,
                TemporaryReviewStatus = source.TemporaryReviewStatus?.ToString(),
                Ukprn = source.Ukprn,
                VacancyReference = source.VacancyReference,
                VacancyTitle = source.VacancyTitle,
                WithdrawnDate = source.WithdrawnDate,
            };
        }
    }
}