using System.Collections.Generic;

namespace SFA.DAS.Recruit.Application.Report.Query.GetReportsByUkprn;

public record GetReportsByUkprnQueryResult(List<Contracts.ApiResponses.Report> Reports);