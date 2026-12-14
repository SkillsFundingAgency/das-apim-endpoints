using SFA.DAS.EmployerFinanceJobs.Domain.Enums;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Constants;

namespace SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;

public sealed record ImportLearnersApprenticeship
{
    public long Id { get; init; }
    public bool IsTransfer { get; init; }
    public string Uln { get; init; } = string.Empty;
    public DateTime DateOfBirth { get; init; }
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }
    public long ProviderId { get; init; }
    public DateTime ApprovedOn { get; init; }
    public LearningType LearningType { get; init; }
    public ApprenticeshipStatus ApprenticeshipStatus { get; init; }
    public decimal? TotalAgreedPrice { get; init; }
    public DateTime? FreezedDate { get; init; }

    public static ImportLearnersApprenticeship From(
        GetCommittedLearnersCostByAccountIdResponse.ApprenticeshipDetailsResponse source,
        bool isTransfer) =>
        new()
        {
            Id = source.Id,
            IsTransfer = isTransfer,
            Uln = source.Uln,
            DateOfBirth = source.DateOfBirth,
            StartDate = source.StartDate,
            EndDate = source.EndDate,
            ProviderId = source.ProviderId,
            ApprovedOn = source.ApprovedOn!.Value,
            LearningType = source.LearningType,
            ApprenticeshipStatus = source.ApprenticeshipStatus,
            TotalAgreedPrice = source.TotalAgreedPrice,
            FreezedDate = source.FreezedDate,
        };
}

public sealed record ProviderPaymentPriority(long ProviderId, int PriorityOrder);

public sealed record ImportLearnersBatchResult
{
    public int RecordsProcessed { get; init; }
    public int FailedRecordsCount { get; init; }
    public List<long> FailedApprenticeshipIds { get; init; } = [];
}
