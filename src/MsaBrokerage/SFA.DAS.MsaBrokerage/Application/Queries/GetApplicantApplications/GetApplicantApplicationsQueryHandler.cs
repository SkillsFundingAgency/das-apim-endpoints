using System.Collections.Generic;
using System.Linq;
using System.Net;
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

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplicantApplications;

public class GetApplicantApplicationsQueryHandler(
    ICandidateApiClient<CandidateApiConfiguration> candidateApiClient,
    IVacancyDetailsService vacancyDetailsService)
    : IRequestHandler<GetApplicantApplicationsQuery, GetApplicantApplicationsQueryResult>
{
    public async Task<GetApplicantApplicationsQueryResult> Handle(GetApplicantApplicationsQuery request, CancellationToken cancellationToken)
    {
        var candidateResponse = await candidateApiClient.GetWithResponseCode<GetCandidateResponse>(
            new GetCandidateRequest(request.ApplicantId));

        if (candidateResponse.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        candidateResponse.EnsureSuccessStatusCode();

        if (candidateResponse.Body == null || candidateResponse.Body.IsDeleted)
        {
            return null;
        }

        var applicationsResponse = await candidateApiClient.GetWithResponseCode<GetApplicationsResponse>(
            new GetCandidateApplicationsRequest(request.ApplicantId));

        applicationsResponse.EnsureSuccessStatusCode();

        var applications = (applicationsResponse.Body?.Applications ?? new List<ApplicationItem>())
            .Select(application => (CandidateApplication)application)
            .Where(application => !application.IsDraft)
            .ToList();

        await vacancyDetailsService.AddVacancyDetails(applications);

        return new GetApplicantApplicationsQueryResult
        {
            ApplicantId = request.ApplicantId,
            Applications = applications
        };
    }
}
