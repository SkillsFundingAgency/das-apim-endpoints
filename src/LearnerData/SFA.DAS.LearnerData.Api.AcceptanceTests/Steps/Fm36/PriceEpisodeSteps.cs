using DC.ILR.FundingService.FM36.FundingOutput.Model.Output;
using FluentAssertions;
using TechTalk.SpecFlow;

namespace SFA.DAS.LearnerData.Api.AcceptanceTests.Steps.Fm36;

[Binding]
public class PriceEpisodeSteps(ScenarioContext scenarioContext)
{
    [Then(@"there are (.*) price episodes")]
    public void ThenThereArePriceEpisodes(int expectedPriceEpisodeCount)
    {
        var learner = scenarioContext.Get<List<FM36Learner>>().First();

        learner.PriceEpisodes.Count.Should().Be(expectedPriceEpisodeCount);
    }
}
