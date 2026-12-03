using MediatR;

namespace SFA.DAS.FindAnApprenticeship.Application.Queries.GetAddresses
{
    public class GetAddressesQuery(string query) : IRequest<GetAddressesQueryResult>
    {
        public string Postcode { get; } = query;
    }
}
