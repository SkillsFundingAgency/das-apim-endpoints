using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.MsaBrokerage.InnerApi.Requests;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;
using SFA.DAS.MsaBrokerage.Models;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplicant;

public class GetApplicantQueryHandler(ICandidateApiClient<CandidateApiConfiguration> candidateApiClient)
    : IRequestHandler<GetApplicantQuery, GetApplicantQueryResult>
{
    public async Task<GetApplicantQueryResult> Handle(GetApplicantQuery request, CancellationToken cancellationToken)
    {
        var response = await candidateApiClient.GetWithResponseCode<GetCandidateResponse>(
            new GetCandidateRequest(request.ApplicantId));

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        if (response.Body == null || response.Body.IsDeleted)
        {
            return null;
        }

        Candidate applicant = response.Body;
        return new GetApplicantQueryResult { Applicant = applicant };
    }
}
