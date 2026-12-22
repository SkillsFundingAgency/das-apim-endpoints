using System;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;

namespace SFA.DAS.MsaBrokerage.Models;

public class CandidateApplication
{
    public Guid Id { get; set; }
    public Guid CandidateId { get; set; }
    public string VacancyReference { get; set; }

    public string Status { get; set; }

    public DateTime CreatedDate { get; set; }
    public DateTime? SubmittedDate { get; set; }
    public DateTime? ResponseDate { get; set; }

    public string Standard { get; set; }

    public string EmployerName { get; set; }

    public string FormattedVacancyReference
    {
        get
        {
            if (string.IsNullOrWhiteSpace(VacancyReference)) return null;
            var trimmed = VacancyReference.Trim();
            return trimmed.StartsWith("VAC", StringComparison.OrdinalIgnoreCase)
                ? "VAC" + trimmed[3..]
                : "VAC" + trimmed;
        }
    }

    public long? VacancyReferenceNumber =>
        long.TryParse(FormattedVacancyReference?[3..], out var number) ? number : (long?)null;

    public bool IsDraft => string.Equals(Status, "Draft", StringComparison.OrdinalIgnoreCase);

    public string DisplayStatus => string.Equals(Status, "UnSuccessful", StringComparison.OrdinalIgnoreCase)
        ? "Unsuccessful"
        : Status;

    public DateTime ApplicationSubmissionDate => DateTime.SpecifyKind(SubmittedDate ?? CreatedDate, DateTimeKind.Utc);

    public static implicit operator CandidateApplication(ApplicationItem source)
    {
        if (source == null) return null;

        return new CandidateApplication
        {
            Id = source.Id,
            CandidateId = source.CandidateId,
            VacancyReference = source.VacancyReference,
            Status = source.Status,
            CreatedDate = source.CreatedDate,
            SubmittedDate = source.SubmittedDate,
            ResponseDate = source.ResponseDate
        };
    }
}
