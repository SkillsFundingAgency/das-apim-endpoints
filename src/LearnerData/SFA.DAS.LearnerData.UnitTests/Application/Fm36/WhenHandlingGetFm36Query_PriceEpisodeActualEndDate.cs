using SFA.DAS.LearnerData.UnitTests.Application.Fm36.TestHelpers;

namespace SFA.DAS.LearnerData.UnitTests.Application.Fm36;

[TestFixture]
public class WhenHandlingGetFm36Query_PriceEpisodeActualEndDate
{
    // The simple apprenticeship runs 2020-01-01 to 2021-01-01, so in academic year 1920 its price episode is cut off by the end of the academic year
    private const int AcademicYearEndingBeforeTheApprenticeshipEnds = 1920;
    private static readonly DateOnly EndOfThatAcademicYear = new(2020, 7, 31);

    [Test]
    public async Task AndLearnerIsStillInLearningAtTheEndOfTheAcademicYearThenBothActualEndDatesAreTheAcademicYearEnd()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship);

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: AcademicYearEndingBeforeTheApprenticeshipEnds);

        // Assert
        var priceEpisode = testFixture.Result.Items.Single().PriceEpisodes.Single();
        priceEpisode.PriceEpisodeValues.PriceEpisodeActualEndDate.Should().Be(EndOfThatAcademicYear);
        priceEpisode.PriceEpisodeValues.PriceEpisodeActualEndDateIncEPA.Should().Be(EndOfThatAcademicYear);
    }

    [Test]
    public async Task AndLearnerHasWithdrawnThenActualEndDateIsTheLastDayOfLearningAndNotTheAcademicYearEnd()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship);
        var lastDayOfLearning = new DateTime(2020, 3, 15);
        var learning = testFixture.UnpagedLearningsResponse.Single();
        learning.WithdrawnDate = lastDayOfLearning;
        learning.Episodes.Single().LastDayOfLearning = lastDayOfLearning;

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: AcademicYearEndingBeforeTheApprenticeshipEnds);

        // Assert
        var priceEpisode = testFixture.Result.Items.Single().PriceEpisodes.Single();
        priceEpisode.PriceEpisodeValues.PriceEpisodeActualEndDate.Should().Be(DateOnly.FromDateTime(lastDayOfLearning));
        priceEpisode.PriceEpisodeValues.PriceEpisodeActualEndDateIncEPA.Should().BeNull();
    }

    [Test]
    public async Task AndLearnerHasCompletedThenActualEndDateIncEpaIsTheCompletionDateAndActualEndDateIsNotTheAcademicYearEnd()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship);
        var completionDate = new DateTime(2020, 5, 20);
        testFixture.UnpagedLearningsResponse.Single().CompletionDate = completionDate;

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: AcademicYearEndingBeforeTheApprenticeshipEnds);

        // Assert
        var priceEpisode = testFixture.Result.Items.Single().PriceEpisodes.Single();
        priceEpisode.PriceEpisodeValues.PriceEpisodeActualEndDateIncEPA.Should().Be(DateOnly.FromDateTime(completionDate));
        priceEpisode.PriceEpisodeValues.PriceEpisodeActualEndDate.Should().BeNull();
    }

    [Test]
    public async Task AndPriceEpisodeEndsWithinTheAcademicYearThenNoAcademicYearEndIsReported()
    {
        // Arrange (the simple apprenticeship ends 2021-01-01, inside academic year 2021)
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship);

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: 2021);

        // Assert
        var priceEpisode = testFixture.Result.Items.Single().PriceEpisodes.Single();
        priceEpisode.PriceEpisodeValues.PriceEpisodeActualEndDate.Should().BeNull();
        priceEpisode.PriceEpisodeValues.PriceEpisodeActualEndDateIncEPA.Should().BeNull();
    }
}
