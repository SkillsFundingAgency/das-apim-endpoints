using MediatR;

namespace SFA.DAS.FindAnApprenticeship.Application.Queries.GetGeoPoint
{
    public class GetGeoPointQuery(string postcode) : IRequest<GetGeoPointQueryResult>
    {
        public string Postcode { get; } = postcode;
    }
}
