namespace SFA.DAS.FindApprenticeshipJobs.Domain.EmailTemplates;

public class EmailEnvironmentHelper(string environmentName)
{
    public string CandidateApplicationUrl { get; } = $"{GetBaseUrl(environmentName)}applications";
    public string VacancyUrl { get; } = $"{GetBaseUrl(environmentName)}vacancies";
    public string SettingsUrl { get; } = $"{GetBaseUrl(environmentName)}settings";
    public string SearchUrl => $"{GetBaseUrl(environmentName)}apprenticeships";
    public string SavedSearchUnSubscribeUrl => $"{GetBaseUrl(environmentName)}saved-searches/unsubscribe?id=";

    public string VacancyDetailsUrl { get; set; } =
        $"{GetBaseUrl(environmentName)}apprenticeship/{{vacancy-reference}}";

    private static string GetBaseUrl(string environmentName)
    {
        return environmentName.Equals("PRD", StringComparison.CurrentCultureIgnoreCase)
            ? "https://findapprenticeship.service.gov.uk/"
            : $"https://{environmentName.ToLower()}-findapprenticeship.apprenticeships.education.gov.uk/";
    }
}