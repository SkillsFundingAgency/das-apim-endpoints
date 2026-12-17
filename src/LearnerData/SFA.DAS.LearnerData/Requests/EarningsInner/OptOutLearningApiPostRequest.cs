using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.LearnerData.Requests.EarningsInner;

/// <summary>FLP-2287 option 1 spike: removes all earnings for the learning from Earnings and tells Payments.</summary>
public class OptOutLearningApiPostRequest(Guid learningKey, OptOutLearningRequest data) : IPostApiRequest
{
    public string PostUrl { get; } = $"learning/{learningKey}/opt-out";
    public object Data { get; set; } = data;
}

public class OptOutLearningRequest
{
    public long Ukprn { get; set; }
    public Guid LearnerKey { get; set; }
    public string LearnerRef { get; set; } = string.Empty;
}
