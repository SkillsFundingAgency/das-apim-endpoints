namespace SFA.DAS.LearnerData.Responses.LearningInner;

public class LearningForOptOutResponse
{
    public Guid LearningKey { get; set; }
    public Guid LearnerKey { get; set; }
    public string? LearnerRef { get; set; }
}
