using System.Text.Json.Serialization;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Responses
{
    public class GetApprenticeshipCountResponse
    {
        [JsonPropertyName("totalVacancies")]
        public long TotalVacancies { get; set; }
    }
}