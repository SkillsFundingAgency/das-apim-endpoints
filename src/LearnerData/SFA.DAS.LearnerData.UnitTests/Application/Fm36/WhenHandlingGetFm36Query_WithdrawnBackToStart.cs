using SFA.DAS.LearnerData.UnitTests.Application.Fm36.TestHelpers;

namespace SFA.DAS.LearnerData.UnitTests.Application.Fm36;

[TestFixture]
public class WhenHandlingGetFm36Query_WithdrawnBackToStart
{
    // Apprenticeships in the test fixture start on 2020-01-01, which is in academic year 1920
    private const int AcademicYearOfStartDate = 1920;

    [Test]
    public async Task AndLastDayOfLearningIsTheStartDateThenNoPriceEpisodeIsReturned()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship);
        WithdrawBackToStart(testFixture);

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: AcademicYearOfStartDate);

        // Assert
        var learner = testFixture.Result.Items.Should().ContainSingle().Subject;
        learner.PriceEpisodes.Should().BeEmpty();
    }

    [Test]
    public async Task AndLastDayOfLearningIsTheStartDateThenTheProgrammeAimIsStillReturned()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship);
        WithdrawBackToStart(testFixture);

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: AcademicYearOfStartDate);

        // Assert
        var learner = testFixture.Result.Items.Should().ContainSingle().Subject;
        learner.LearningDeliveries.Should().ContainSingle(x => x.AimSeqNumber == 1);
    }

    [Test]
    public async Task AndLastDayOfLearningIsTheStartDateThenEnglishAndMathsAimsAreStillReturned()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.ApprenticeshipWithEnglish);
        WithdrawBackToStart(testFixture);

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: AcademicYearOfStartDate);

        // Assert
        var learner = testFixture.Result.Items.Should().ContainSingle().Subject;
        learner.PriceEpisodes.Should().BeEmpty();
        learner.LearningDeliveries.Select(x => x.AimSeqNumber).Should().BeEquivalentTo([1, 2]);
        learner.LearningDeliveries.Single(x => x.AimSeqNumber == 2).LearningDeliveryValues.LearnDelMathEng.Should().BeTrue();
    }

    [Test]
    public async Task AndLastDayOfLearningIsAfterTheStartDateThenPriceEpisodesAreReturned()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship);
        var learning = testFixture.UnpagedLearningsResponse.Single();
        learning.WithdrawnDate = learning.StartDate.AddDays(1);
        learning.Episodes.ForEach(x => x.LastDayOfLearning = learning.WithdrawnDate);

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: AcademicYearOfStartDate);

        // Assert
        var learner = testFixture.Result.Items.Should().ContainSingle().Subject;
        learner.PriceEpisodes.Should().NotBeEmpty();
    }

    [Test]
    public async Task AndThereIsNoLastDayOfLearningThenPriceEpisodesAreReturned()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship);

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: AcademicYearOfStartDate);

        // Assert
        var learner = testFixture.Result.Items.Should().ContainSingle().Subject;
        learner.PriceEpisodes.Should().NotBeEmpty();
    }

    private static void WithdrawBackToStart(GetFm36QueryTestFixture testFixture)
    {
        var learning = testFixture.UnpagedLearningsResponse.Single();
        learning.WithdrawnDate = learning.StartDate;
        learning.Episodes.ForEach(x => x.LastDayOfLearning = learning.StartDate);
    }
}
