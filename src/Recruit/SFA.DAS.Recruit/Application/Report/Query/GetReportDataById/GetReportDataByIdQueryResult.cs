using System.Collections.Generic;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Report.Query.GetReportDataById;

public record GetReportDataByIdQueryResult
{
    public List<ApplicationSummaryReport> Reports { get; set; } = [];
}
