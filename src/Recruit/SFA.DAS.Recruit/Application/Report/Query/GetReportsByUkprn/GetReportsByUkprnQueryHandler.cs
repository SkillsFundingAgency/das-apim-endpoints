using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;

namespace SFA.DAS.Recruit.Application.Report.Query.GetReportsByUkprn;

public class GetReportsByUkprnQueryHandler(IRecruitApiClient apiClient) : IRequestHandler<GetReportsByUkprnQuery, GetReportsByUkprnQueryResult>
{
    public async Task<GetReportsByUkprnQueryResult> Handle(GetReportsByUkprnQuery request, CancellationToken cancellationToken)
    {
        var response = await apiClient.Get<List<Contracts.ApiResponses.Report>>(new GetReportsByUkprnProviderApiRequest(request.Ukprn));
        return new GetReportsByUkprnQueryResult(response);
    }
}