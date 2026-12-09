using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.InnerApi.Requests;
public record GetApplicationReviewsByVacancyReferenceAndTempStatusApiRequest(
    long VacancyReference,
    ApplicationReviewStatus Status) : IGetApiRequest
{
    public string GetUrl => $"api/applicationReviews/{VacancyReference}/temp-status/{Status}";
}