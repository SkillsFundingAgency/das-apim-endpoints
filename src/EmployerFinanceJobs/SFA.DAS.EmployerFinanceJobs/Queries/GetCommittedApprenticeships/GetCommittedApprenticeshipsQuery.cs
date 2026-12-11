using MediatR;
using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;

namespace SFA.DAS.EmployerFinanceJobs.Queries.GetCommittedApprenticeships;

public sealed record GetCommittedApprenticeshipsQuery(
    long AccountId,
    bool IsTransferOut,
    DateTime? LastSuccessfulImportDate,
    int PageNumber,
    int PageSize) : IRequest<GetCommittedApprenticeshipsResult>;

public sealed record GetCommittedApprenticeshipsResult
{
    public int TotalApprenticeshipsFound { get; init; }
    public List<ImportLearnersApprenticeship> Apprenticeships { get; init; } = [];
}
