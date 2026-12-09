using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Responses;

namespace SFA.DAS.FindAnApprenticeship.Application.Queries.GetGeoPoint
{
    public class GetGeoPointQueryResult(GetGeoPointResponse response)
    {
        public GetGeoPointResponse GetPointResponse { get; } = response;
    }
}