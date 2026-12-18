using System.Collections.Generic;
using SFA.DAS.MsaBrokerage.Models;

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplicants;

public class GetApplicantsQueryResult
{
    public List<Candidate> Applicants { get; set; } = [];
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
}
