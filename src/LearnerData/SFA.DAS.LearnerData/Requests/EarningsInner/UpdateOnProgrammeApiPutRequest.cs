using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.LearnerData.Enums;
using SFA.DAS.LearnerData.Shared;
using System.Diagnostics;

namespace SFA.DAS.LearnerData.Requests.EarningsInner;

public class UpdateOnProgrammeApiPutRequest(Guid learningKey, UpdateOnProgrammeRequest data) : IPutApiRequest<UpdateOnProgrammeRequest>
{
    public string PutUrl { get; } = $"learning/{learningKey}/on-programme";
    public UpdateOnProgrammeRequest Data { get; set; } = data;
}

public class UpdateOnProgrammeRequest
{
    public Guid ApprenticeshipEpisodeKey { get; set; }
    public DateTime? CompletionDate { get; set; }
    public DateTime? WithdrawalDate { get; set; }
    public DateTime? PauseDate { get; set; }
    public DateTime? AchievementDate { get; set; }
    public DateTime DateOfBirth { get; set; }
    public int? FundingBandMaximum { get; set; }
    public bool IncludesFundingBandMaximumUpdate { get; set; }
    public List<PriceItem> Prices { get; set; } = [];
    public List<PeriodInLearningItem> PeriodsInLearning { get; set; } = [];
    public Care Care { get; set; }
    public List<LearningSupport> LearningSupport { get; set; } = [];
    public bool FurtherApprovalRequired { get; set; }
    public ApprovedLearningDetails? ApprovedLearningDetails { get; set; }
}

public class ApprovedLearningDetails
{
    public long ApprovalsApprenticeshipId { get; set; }
    public string Uln { get; set; } = string.Empty;
    public long Ukprn { get; set; }
    public string TrainingCode { get; set; } = string.Empty;
    public long EmployerAccountId { get; set; }
    public long FundingAccountId { get; set; }
    public EmployerType EmployerType { get; set; }
}

public class PriceItem
{
    public Guid Key { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TrainingPrice { get; set; }
    public decimal? EndPointAssessmentPrice { get; set; }
    public decimal TotalPrice { get; set; }
}

[DebuggerDisplay("Start={StartDate.ToString(\"yyyy-MM-dd\")}, End={EndDate?.ToString(\"yyyy-MM-dd\") ?? \"(in progress)\"}")]
public class PeriodInLearningItem
{
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime OriginalExpectedEndDate { get; set; }
}

public class Care
{
    public bool HasEHCP { get; set; }
    public bool IsCareLeaver { get; set; }
    public bool CareLeaverEmployerConsentGiven { get; set; }
}
