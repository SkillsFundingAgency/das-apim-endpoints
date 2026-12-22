using System.Collections.Generic;
using SFA.DAS.MsaBrokerage.Models;

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplications;

public class GetApplicationsQueryResult
{
    public List<CandidateApplication> Applications { get; set; } = [];
    public int PageNumber { get; set; }
    public int TotalCount { get; set; }
}
