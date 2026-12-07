using System;
using System.Collections.Generic;
using System.Linq;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Extensions;
using Address = SFA.DAS.SharedOuterApi.Types.Models.Address;
using AvailableWhere = SFA.DAS.SharedOuterApi.Types.Domain.AvailableWhere;
using OwnerType = SFA.DAS.Recruit.Domain.Vacancy.OwnerType;
using ReviewStatus = SFA.DAS.SharedOuterApi.Types.Domain.Recruit.ReviewStatus;
using RuleOutcome = SFA.DAS.SharedOuterApi.Types.Domain.Recruit.RuleOutcome;

namespace SFA.DAS.Recruit.Api.Models;

public class VacancyReviewDto
{
    public Guid Id { get; init; }
    public long VacancyReference { get; init; }
    public required string VacancyTitle { get; init; }
    public required DateTime CreatedDate { get; init; }
    public required DateTime SlaDeadLine { get; init; }
    public DateTime? ReviewedDate { get; init; }
    public required ReviewStatus Status { get; init; }
    public int SubmissionCount { get; init; }
    public string ReviewedByUserEmail { get; init; }
    public string? SubmittedByUserEmail { get; init; }
    public string SubmittedByUserId { get; init; }
    public DateTime? ClosedDate { get; init; }
    public string ManualOutcome { get; set; }
    public string ManualQaComment { get; init; }
    public required List<string> ManualQaFieldIndicators { get; init; }
    public string AutomatedQaOutcome { get; set; }
    public List<RuleOutcome> AutomatedQaOutcomeIndicators { get; init; } = [];
    public required List<string> DismissedAutomatedQaOutcomeIndicators { get; init; }
    public required List<string> UpdatedFieldIdentifiers { get; init; }
    public required string VacancySnapshot { get; set; }
    public long AccountLegalEntityId { get; set; }
    public OwnerType OwnerType { get; set; }
    public long AccountId { get; set; }
    public int Ukprn { get; set; }
    public Guid VacancyId { get; set; }
    public string HashedAccountId { get; set; }
    public string EmployerName { get; set; }
    public List<Address> EmployerLocations { get; set; }
    public AvailableWhere EmployerLocationOption { get; set; }

    public static VacancyReviewDto From(VacancyReview source)
    {
        RuleOutcome MapRuleOutcome(Contracts.ApiResponses.RuleOutcome ruleOutcome)
        {
            return new RuleOutcome
            {
                Data = ruleOutcome.Data,
                Id = ruleOutcome.Id,
                Narrative = ruleOutcome.Narrative,
                RuleId = ruleOutcome.RuleId switch
                {
                    RuleId.ProfanityChecks => SharedOuterApi.Types.Domain.Recruit.RuleId.ProfanityChecks,
                    RuleId.BannedPhraseChecks => SharedOuterApi.Types.Domain.Recruit.RuleId.BannedPhraseChecks,
                    RuleId.VacancyAnonymous => SharedOuterApi.Types.Domain.Recruit.RuleId.VacancyAnonymous,
                    _ => throw new ArgumentOutOfRangeException()
                },
                Score = ruleOutcome.Score,
                Target = ruleOutcome.Target,
                Details = ruleOutcome.Details?.Select(MapRuleOutcome)
            };
        }
        
        return new VacancyReviewDto
        {
            AccountId = source.AccountId,
            AccountLegalEntityId = source.AccountLegalEntityId,
            AutomatedQaOutcome = source.AutomatedQaOutcome,
            AutomatedQaOutcomeIndicators = source.AutomatedQaOutcomeIndicators?.Select(MapRuleOutcome).ToList(),
            ClosedDate = source.ClosedDate,
            CreatedDate = source.CreatedDate,
            DismissedAutomatedQaOutcomeIndicators = [.. source.DismissedAutomatedQaOutcomeIndicators],
            Id = source.Id,
            ManualOutcome = source.ManualOutcome,
            ManualQaComment = source.ManualQaComment,
            ManualQaFieldIndicators = [.. source.ManualQaFieldIndicators],
            OwnerType = source.OwnerType.ToString().ToEnum<OwnerType>(),
            ReviewedByUserEmail = source.ReviewedByUserEmail,
            ReviewedDate = source.ReviewedDate,
            SlaDeadLine = source.SlaDeadLine,
            Status = source.Status.ToString().ToEnum<ReviewStatus>(),
            SubmissionCount = source.SubmissionCount,
            SubmittedByUserEmail = source.SubmittedByUserEmail,
            SubmittedByUserId = source.SubmittedByUserId.ToString(),
            Ukprn = (int)source.Ukprn,
            UpdatedFieldIdentifiers = [.. source.UpdatedFieldIdentifiers],
            VacancyReference = ParseVacancyReference(source.VacancyReference),
            VacancySnapshot = source.VacancySnapshot,
            VacancyTitle =  source.VacancyTitle,
        };
    }
    
    public static VacancyReview ToContract(VacancyReviewDto source)
    {
        Contracts.ApiResponses.RuleOutcome MapRuleOutcome(RuleOutcome ruleOutcome)
        {
            return new Contracts.ApiResponses.RuleOutcome
            {
                Data = ruleOutcome.Data,
                Id = ruleOutcome.Id,
                Narrative = ruleOutcome.Narrative,
                RuleId = ruleOutcome.RuleId switch
                {
                    SharedOuterApi.Types.Domain.Recruit.RuleId.ProfanityChecks => RuleId.ProfanityChecks,
                    SharedOuterApi.Types.Domain.Recruit.RuleId.BannedPhraseChecks => RuleId.BannedPhraseChecks,
                    SharedOuterApi.Types.Domain.Recruit.RuleId.VacancyAnonymous => RuleId.VacancyAnonymous,
                    _ => throw new ArgumentOutOfRangeException()
                },
                Score = ruleOutcome.Score,
                Target = ruleOutcome.Target,
                Details = ruleOutcome.Details?.Select(MapRuleOutcome).ToList()
            };
        }
        
        return new VacancyReview
        {
            AccountId = source.AccountId,
            AccountLegalEntityId = source.AccountLegalEntityId,
            AutomatedQaOutcome = source.AutomatedQaOutcome,
            AutomatedQaOutcomeIndicators = source.AutomatedQaOutcomeIndicators?.Select(MapRuleOutcome).ToList() ?? [],
            ClosedDate = source.ClosedDate,
            CreatedDate = source.CreatedDate,
            DismissedAutomatedQaOutcomeIndicators = [.. source.DismissedAutomatedQaOutcomeIndicators],
            Id = source.Id,
            ManualOutcome = source.ManualOutcome,
            ManualQaComment = source.ManualQaComment,
            ManualQaFieldIndicators = [.. source.ManualQaFieldIndicators],
            OwnerType = source.OwnerType.ToString().ToEnum<Contracts.ApiResponses.OwnerType>(),
            ReviewedByUserEmail = source.ReviewedByUserEmail,
            ReviewedDate = source.ReviewedDate,
            SlaDeadLine = source.SlaDeadLine,
            Status = source.Status.ToString().ToEnum<Contracts.ApiResponses.ReviewStatus>(),
            SubmissionCount = source.SubmissionCount,
            SubmittedByUserEmail = source.SubmittedByUserEmail,
            SubmittedByUserId = Guid.TryParse(source.SubmittedByUserId, out var submittedByUserId) ? submittedByUserId : Guid.Empty,
            Ukprn = source.Ukprn,
            UpdatedFieldIdentifiers = [.. source.UpdatedFieldIdentifiers],
            VacancyReference = source.VacancyReference.ToString(),
            VacancySnapshot = source.VacancySnapshot,
            VacancyTitle =  source.VacancyTitle,
        };
    }

    private static long ParseVacancyReference(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
            return 0;

        reference = reference.ToUpperInvariant();

        return reference.StartsWith("VAC") &&
               long.TryParse(reference.AsSpan(3), out var result)
            ? result
            : 0;
    }
}