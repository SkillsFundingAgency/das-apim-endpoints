using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.Application.Report.Query.GetReportsByUkprn;

public class GetReportsByUkprnQueryHandler(IRecruitApiClient<RecruitApiConfiguration> apiClient) : IRequestHandler<GetReportsByUkprnQuery, GetReportsByUkprnQueryResult>
{
    public async Task<GetReportsByUkprnQueryResult> Handle(GetReportsByUkprnQuery request, CancellationToken cancellationToken)
    {
        var response = await apiClient.Get<List<Contracts.ApiResponses.Report>>(new GetReportsByUkprnProviderApiRequest(request.Ukprn));
        return new GetReportsByUkprnQueryResult(response);
    }
}