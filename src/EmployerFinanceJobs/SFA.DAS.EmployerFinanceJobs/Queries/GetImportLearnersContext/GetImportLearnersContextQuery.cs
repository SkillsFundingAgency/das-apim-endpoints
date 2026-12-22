using MediatR;
using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;

namespace SFA.DAS.EmployerFinanceJobs.Queries.GetImportLearnersContext;

public sealed record GetImportLearnersContextQuery(long AccountId) : IRequest<GetImportLearnersContextResult>;

public sealed record GetImportLearnersContextResult
{
    public DateOnly? PeriodEndPaymentDate { get; init; }
    public List<ProviderPaymentPriority> ProviderPaymentPriorities { get; init; } = [];
}
