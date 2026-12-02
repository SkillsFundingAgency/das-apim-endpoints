using SFA.DAS.SharedOuterApi.Types.InnerApi.Responses.Location;

namespace SFA.DAS.FindAnApprenticeship.Application.Queries.GetAddresses
{
    public class GetAddressesQueryResult(GetAddressesListResponse response)
    {
        public GetAddressesListResponse AddressesResponse { get; } = response;
    }
}
