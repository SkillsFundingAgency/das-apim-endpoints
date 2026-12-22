using System.Collections.Generic;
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

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplicantAddresses;

public class GetApplicantAddressesQueryHandler(ICandidateApiClient<CandidateApiConfiguration> candidateApiClient)
    : IRequestHandler<GetApplicantAddressesQuery, GetApplicantAddressesQueryResult>
{
    public async Task<GetApplicantAddressesQueryResult> Handle(GetApplicantAddressesQuery request, CancellationToken cancellationToken)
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

        Address address = response.Body.Address;

        return new GetApplicantAddressesQueryResult
        {
            Addresses = address == null ? new List<Address>() : new List<Address> { address }
        };
    }
}
