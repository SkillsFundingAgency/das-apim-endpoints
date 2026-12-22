using System;
using SFA.DAS.MsaBrokerage.Models;

namespace SFA.DAS.MsaBrokerage.Api.Models;

public class ApplicationResponse
{
    public Guid ApplicationId { get; set; }
    public long? VacancyReferenceNumber { get; set; }
    public Guid ApplicantId { get; set; }
    public string Standard { get; set; }
    public string EmployerName { get; set; }
    public DateTime ApplicationSubmissionDate { get; set; }

    public string Status { get; set; }

    public static implicit operator ApplicationResponse(CandidateApplication source)
    {
        if (source == null) return null;

        return new ApplicationResponse
        {
            ApplicationId = source.Id,
            VacancyReferenceNumber = source.VacancyReferenceNumber,
            ApplicantId = source.CandidateId,
            Standard = source.Standard,
            EmployerName = source.EmployerName,
            ApplicationSubmissionDate = source.ApplicationSubmissionDate,
            Status = source.DisplayStatus
        };
    }
}
