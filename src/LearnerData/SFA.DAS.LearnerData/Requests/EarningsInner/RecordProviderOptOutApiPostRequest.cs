using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.LearnerData.Requests.EarningsInner;

/// <summary>FLP-2287 spike (option 2): records the provider's opt-out in Earnings, which fixes the date from which its earnings are removed.</summary>
public class RecordProviderOptOutApiPostRequest(long ukprn) : IPostApiRequest
{
    public string PostUrl { get; } = $"{ukprn}/opt-out";
    public object Data { get; set; } = null!;
}

/// <summary>FLP-2287 spike (option 2): marks the provider's opt-out as fully processed in Earnings.</summary>
public class CompleteProviderOptOutApiPostRequest(long ukprn) : IPostApiRequest
{
    public string PostUrl { get; } = $"{ukprn}/opt-out/complete";
    public object Data { get; set; } = null!;
}
