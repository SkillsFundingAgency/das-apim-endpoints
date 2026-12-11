using MediatR;
using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;

namespace SFA.DAS.EmployerFinanceJobs.Commands.ProcessApprenticeships;

public sealed record ProcessApprenticeshipsCommand(
    long AccountId,
    DateOnly? PeriodEndPaymentDate,
    List<ProviderPaymentPriority> ProviderPaymentPriorities,
    List<ImportLearnersApprenticeship> Apprenticeships) : IRequest<ImportLearnersBatchResult>;
