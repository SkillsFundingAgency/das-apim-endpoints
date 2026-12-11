using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Report.Query.GetReportDataById;

public class GetReportDataByIdQueryHandler(IRecruitApiClient apiClient)
    : IRequestHandler<GetReportDataByIdQuery, GetReportDataByIdQueryResult>
{
    public async Task<GetReportDataByIdQueryResult> Handle(GetReportDataByIdQuery request, CancellationToken cancellationToken)
    {
        var response = await apiClient.Get<GetApplicationSummaryReportResponse>(new GetReportsApplicationSummaryByReportIdDataApiRequest(request.ReportId));
        return new GetReportDataByIdQueryResult
        {
            Reports = response?.Reports.ToList() ?? []
        };
    }
}
