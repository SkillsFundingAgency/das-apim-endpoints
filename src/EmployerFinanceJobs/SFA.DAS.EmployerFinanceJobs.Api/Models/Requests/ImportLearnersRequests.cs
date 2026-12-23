using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;

namespace SFA.DAS.EmployerFinanceJobs.Api.Models.Requests;

public sealed record PostProcessApprenticeshipsRequest
{
    public required long AccountId { get; set; }
    public DateOnly? PeriodEndPaymentDate { get; set; }
    public List<ProviderPaymentPriority> ProviderPaymentPriorities { get; set; } = [];
    public List<ImportLearnersApprenticeship> Apprenticeships { get; set; } = [];
}

public sealed record PostProcessAwaitingPaymentRequest
{
    public required long AccountId { get; set; }
    public required DateOnly PaymentDate { get; set; }
    public List<ApprenticeshipPaymentSummaryResponse> Summaries { get; set; } = [];
}
