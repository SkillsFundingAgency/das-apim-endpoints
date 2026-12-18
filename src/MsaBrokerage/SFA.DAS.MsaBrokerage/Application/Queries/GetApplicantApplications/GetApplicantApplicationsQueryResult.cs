using System;
using System.Collections.Generic;
using SFA.DAS.MsaBrokerage.Models;

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplicantApplications;

public class GetApplicantApplicationsQueryResult
{
    public Guid ApplicantId { get; set; }
    public List<CandidateApplication> Applications { get; set; } = [];
}
