using SFA.DAS.LearnerData.UnitTests.Application.Fm36.TestHelpers;

namespace SFA.DAS.LearnerData.UnitTests.Application.Fm36;

[TestFixture]
public class WhenHandlingGetFm36Query_PriceEpisodeOnProgPayment
{
    private const int AcademicYearWithEarnings = 2021;

    [Test]
    public async Task ThenOnProgPaymentIsTheInstalmentValue()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship);

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: AcademicYearWithEarnings);

        // Assert
        var priceEpisodeValues = testFixture.Result.Items.Single().PriceEpisodes.Single().PriceEpisodeValues;
        priceEpisodeValues.PriceEpisodeInstalmentValue.Should().BeGreaterThan(0);
        priceEpisodeValues.PriceEpisodeOnProgPayment.Should().Be(priceEpisodeValues.PriceEpisodeInstalmentValue);
    }
}
