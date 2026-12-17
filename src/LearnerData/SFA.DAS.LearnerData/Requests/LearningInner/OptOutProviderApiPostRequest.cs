using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.LearnerData.Requests.LearningInner;

/// <summary>FLP-2287 option 1 spike: moves all the provider's DAS-funded episodes to SLD funding.</summary>
public class OptOutProviderApiPostRequest(long ukprn) : IPostApiRequest
{
    public string PostUrl { get; } = $"{ukprn}/opt-out";
    public object Data { get; set; } = null!;
}
