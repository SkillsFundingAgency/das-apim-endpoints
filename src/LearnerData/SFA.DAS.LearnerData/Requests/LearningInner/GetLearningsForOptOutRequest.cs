using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.LearnerData.Requests.LearningInner;

/// <summary>FLP-2287 option 1 spike: lists all of a provider's learnings.</summary>
public class GetLearningsForOptOutRequest(long ukprn) : IGetApiRequest
{
    public string GetUrl => $"{ukprn}/opt-out/learnings";
}
