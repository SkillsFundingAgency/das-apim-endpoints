using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.MsaBrokerage.InnerApi.Requests;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;
using SFA.DAS.MsaBrokerage.Models;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplicants;

public class GetApplicantsQueryHandler(ICandidateApiClient<CandidateApiConfiguration> candidateApiClient)
    : IRequestHandler<GetApplicantsQuery, GetApplicantsQueryResult>
{
    public async Task<GetApplicantsQueryResult> Handle(GetApplicantsQuery request, CancellationToken cancellationToken)
    {
        var response = await candidateApiClient.GetWithResponseCode<GetPagedCandidatesResponse>(
            new GetPagedCandidatesRequest(request.AddedFromDate, request.PageNumber, request.PageSize));

        response.EnsureSuccessStatusCode();

        return new GetApplicantsQueryResult
        {
            Applicants = (response.Body?.Candidates ?? new List<CandidateItem>())
                .Select(candidate => (Candidate)candidate)
                .ToList(),
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = response.Body?.TotalCount ?? 0
        };
    }
}
