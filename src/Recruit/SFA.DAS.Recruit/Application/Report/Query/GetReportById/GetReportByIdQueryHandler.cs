using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;

namespace SFA.DAS.Recruit.Application.Report.Query.GetReportById;

public class GetReportByIdQueryHandler(IRecruitApiClient apiClient) : IRequestHandler<GetReportByIdQuery, GetReportByIdQueryResult>
{
    public async Task<GetReportByIdQueryResult> Handle(GetReportByIdQuery request, CancellationToken cancellationToken)
    {
        var response = await apiClient.Get<Contracts.ApiResponses.Report>(new GetReportsByReportIdApiRequest(request.ReportId));
        return new GetReportByIdQueryResult(response);
    }
}