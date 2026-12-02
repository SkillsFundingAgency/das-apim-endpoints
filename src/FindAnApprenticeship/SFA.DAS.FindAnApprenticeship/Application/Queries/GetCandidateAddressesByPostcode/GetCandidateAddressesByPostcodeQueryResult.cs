using System.Collections.Generic;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Responses;
using SFA.DAS.SharedOuterApi.Types.InnerApi.Responses.Location;

namespace SFA.DAS.FindAnApprenticeship.Application.Queries.GetCandidateAddressesByPostcode;
public class GetCandidateAddressesByPostcodeQueryResult(
    GetCandidateAddressApiResponse source,
    GetAddressesListResponse response,
    string postcode)
{
    public string? Postcode { get; set; } = postcode;
    public string? Uprn { get; set; } = source?.Uprn;
    public IEnumerable<GetAddressesListItem> Addresses { get; set; } = response.Addresses;
}
