using System;

namespace SFA.DAS.Recruit.Domain;

public class EmailEnvironmentHelper(string environmentName)
{
    public string CandidateApplicationUrl { get; } = $"{GetBaseUrl(environmentName)}applications";
    public string LiveVacancyUrl { get; } = $"{GetBaseUrl(environmentName)}apprenticeship/{{0}}";
    public string NotificationsSettingsProviderUrl { get; } = $"{GetRecruitBaseUrlProvider(environmentName)}{{0}}/notifications-manage/";
    public string NotificationsSettingsEmployerUrl { get; } = $"{GetRecruitBaseUrlEmployer(environmentName)}accounts/{{0}}/notifications-manage/";
    public string ReviewVacancyReviewInRecruitEmployerUrl { get; } = $"{GetRecruitBaseUrlEmployer(environmentName)}accounts/{{0}}/vacancies/{{1}}/check-answers/";
    public string ReviewVacancyReviewInRecruitProviderUrl { get; } = $"{GetRecruitBaseUrlProvider(environmentName)}{{0}}/vacancies/{{1}}/check-your-answers/";
    public string ApplicationReviewSharedEmployerUrl { get; } = $"{GetRecruitBaseUrlEmployer(environmentName)}accounts/{{0}}/vacancies/{{1}}/applications/{{2}}/?vacancySharedByProvider=True";
    public string ManageVacancyProviderUrl { get; } = $"{GetRecruitBaseUrlProvider(environmentName)}{{0}}/vacancies/{{1}}/manage/";
    public string ManageAdvertUrl { get; } = $"{GetRecruitBaseUrlEmployer(environmentName)}accounts/{{0}}/vacancies/{{1}}/manage/";
    

    private static string GetBaseUrl(string environmentName)
    {
        return environmentName.Equals("PRD", StringComparison.CurrentCultureIgnoreCase)
            ? "https://findapprenticeship.service.gov.uk/"
            : $"https://{environmentName.ToLower()}-findapprenticeship.apprenticeships.education.gov.uk/";
    }
    private static string GetRecruitBaseUrlEmployer(string environmentName)
    {
        return environmentName.Equals("PRD", StringComparison.CurrentCultureIgnoreCase)
            ? "https://recruit.manage-apprenticeships.service.gov.uk/"
            : $"https://recruit.{environmentName.ToLower()}-eas.apprenticeships.education.gov.uk/";
    }
    private static string GetRecruitBaseUrlProvider(string environmentName)
    {
        return environmentName.Equals("PRD", StringComparison.CurrentCultureIgnoreCase)
            ? "https://recruit.providers.apprenticeships.education.gov.uk/"
            : $"https://recruit.{environmentName.ToLower()}-pas.apprenticeships.education.gov.uk/";
    }
}