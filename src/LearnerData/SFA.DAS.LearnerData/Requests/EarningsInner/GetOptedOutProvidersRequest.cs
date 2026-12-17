using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.LearnerData.Requests.EarningsInner;

/// <summary>FLP-2287 spike: providers that have earnings but are no longer in the opt-in configuration.</summary>
public class GetOptedOutProvidersRequest : IGetApiRequest
{
    public string GetUrl => "/providers/opted-out";
}
