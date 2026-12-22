using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.MsaBrokerage.InnerApi.Requests;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;
using SFA.DAS.MsaBrokerage.Models;
using SFA.DAS.MsaBrokerage.Services;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplications;

public class GetApplicationsQueryHandler(
    ICandidateApiClient<CandidateApiConfiguration> candidateApiClient,
    IVacancyDetailsService vacancyDetailsService)
    : IRequestHandler<GetApplicationsQuery, GetApplicationsQueryResult>
{
    public async Task<GetApplicationsQueryResult> Handle(GetApplicationsQuery request, CancellationToken cancellationToken)
    {
        var response = await candidateApiClient.GetWithResponseCode<GetPagedApplicationsResponse>(
            new GetPagedApplicationsRequest(request.AddedFromDate, request.PageNumber, request.PageSize));

        response.EnsureSuccessStatusCode();

        var applications = (response.Body?.Applications ?? new List<ApplicationItem>())
            .Select(application => (CandidateApplication)application)
            .ToList();

        await vacancyDetailsService.AddVacancyDetails(applications);

        return new GetApplicationsQueryResult
        {
            Applications = applications,
            PageNumber = request.PageNumber,
            TotalCount = response.Body?.TotalCount ?? 0
        };
    }
}
