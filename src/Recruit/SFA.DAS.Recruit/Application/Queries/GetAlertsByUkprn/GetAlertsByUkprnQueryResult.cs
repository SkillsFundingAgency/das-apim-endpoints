using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetAlertsByUkprn;

public record GetAlertsByUkprnQueryResult
{
    public ProviderTransferredVacanciesAlertModel ProviderTransferredVacanciesAlert { get; set; } = new();
    public WithdrawnVacanciesAlertModel WithdrawnVacanciesAlert { get; set; } = new();

    public static GetAlertsByUkprnQueryResult FromResponses(ProviderAlertsModel alertsSource)
    {
        if (alertsSource is null) return new GetAlertsByUkprnQueryResult();

        return new GetAlertsByUkprnQueryResult
        {
            ProviderTransferredVacanciesAlert = alertsSource.ProviderTransferredVacanciesAlert ?? new ProviderTransferredVacanciesAlertModel(),
            WithdrawnVacanciesAlert = alertsSource.WithdrawnVacanciesAlert ?? new WithdrawnVacanciesAlertModel(),
        };
    }
}