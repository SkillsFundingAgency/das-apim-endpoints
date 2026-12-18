using SFA.DAS.LearnerData.Requests;
using SFA.DAS.LearnerData.Responses.EarningsInner;
using System.Text.Json;
using SFA.DAS.LearnerData.TestHelpers;
using SFA.DAS.LearnerData.UnitTests.Application.Fm36.TestHelpers;
using static SFA.DAS.LearnerData.Application.Fm36.Common.EarningsFM36Constants;

namespace SFA.DAS.LearnerData.UnitTests.Application.Fm36.WhenHandlingLearningDeliveries;

public class LearningDeliveryPeriodisedValues
{
    [TestCase(TestScenario.SimpleApprenticeship)]
    [TestCase(TestScenario.ApprenticeshipWithPriceChange)]
    [TestCase(TestScenario.ApprenticeshipWithEnglish)]
    public async Task Then_ReturnsDefaultedValues(TestScenario scenario)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(scenario);

        // Act
        await testFixture.CallSubjectUnderTest();

        // Assert
        testFixture.Result.Should().NotBeNull();

        var apprenticeship = testFixture.UnpagedLearningsResponse.Single();

        var learningDelivery = testFixture.GetLearningDelivery(scenario);

        learningDelivery.LearningDeliveryPeriodisedValues.Should()
            .Contain(x => x.AttributeName == "DisadvFirstPayment" && x.AllValuesAreSetToZero());
        learningDelivery.LearningDeliveryPeriodisedValues.Should()
            .Contain(x => x.AttributeName == "DisadvSecondPayment" && x.AllValuesAreSetToZero());
        learningDelivery.LearningDeliveryPeriodisedValues.Should()
            .Contain(x => x.AttributeName == "LDApplic1618FrameworkUpliftBalancingPayment" && x.AllValuesAreSetToZero());
        learningDelivery.LearningDeliveryPeriodisedValues.Should()
            .Contain(x => x.AttributeName == "LDApplic1618FrameworkUpliftCompletionPayment" && x.AllValuesAreSetToZero());
        learningDelivery.LearningDeliveryPeriodisedValues.Should()
            .Contain(x => x.AttributeName == "LDApplic1618FrameworkUpliftOnProgPayment" && x.AllValuesAreSetToZero());
        learningDelivery.LearningDeliveryPeriodisedValues.Should()
            .Contain(x => x.AttributeName == "LearnDelLearnAddPayment" && x.AllValuesAreSetToZero());
        learningDelivery.LearningDeliveryPeriodisedValues.Should()
            .Contain(x => x.AttributeName == "LearnDelLevyNonPayInd" && x.AllValuesAreSetToZero());
        learningDelivery.LearningDeliveryPeriodisedValues.Should()
            .Contain(x => x.AttributeName == "LearnDelSEMContWaiver" && x.AllValuesAreSetToZero());
        learningDelivery.LearningDeliveryPeriodisedValues.Should()
            .Contain(x => x.AttributeName == "LearnDelESFAContribPct" && x.AllValuesAreSetTo(scenario == TestScenario.ApprenticeshipWithEnglish ? 1.00m : 0.95m)); // english and maths is fully funded
        learningDelivery.LearningDeliveryPeriodisedValues.Should()
            .Contain(x => x.AttributeName == "ProgrammeAimBalPayment" && x.AllValuesAreSetToZero());
        learningDelivery.LearningDeliveryPeriodisedValues.Should()
            .Contain(x => x.AttributeName == "ProgrammeAimCompletionPayment" && x.AllValuesAreSetToZero());
    }

    [Test]
    public async Task Then_ProgrammeAimBalPayment_IsBalancingInstalmentForCompletionPeriod()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship);
        var priceKey = testFixture.UnpagedLearningsResponse.Single().Episodes.Single().Prices.Last().Key;

        // Completed part way through September 2020, so the balancing instalment is in a period that ends after the completion date
        testFixture.SldLearnerData.Single().Delivery.OnProgramme.Single().CompletionDate = new DateTime(2020, 9, 15);
        testFixture.GetEarningEpisode().Instalments.Add(new Instalment
        {
            AcademicYear = 2021,
            DeliveryPeriod = 2,
            Amount = 750,
            EpisodePriceKey = priceKey,
            InstalmentType = "Balancing"
        });

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: 2021);

        // Assert
        var learningDelivery = testFixture.GetLearningDelivery(TestScenario.SimpleApprenticeship);
        var result = learningDelivery.LearningDeliveryPeriodisedValues.Single(x => x.AttributeName == "ProgrammeAimBalPayment");
        result.Period2.Should().Be(750);
        result.Period1.Should().Be(0);
        result.Period3.Should().Be(0);
        result.Period12.Should().Be(0);
    }

    [Test]
    public async Task Then_ProgrammeAimCompletionPayment_IsCompletionInstalmentInPeriodItIsDue()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship);
        var priceKey = testFixture.UnpagedLearningsResponse.Single().Episodes.Single().Prices.Last().Key;

        // The completion instalment is due in the period of the achievement date, which is well after the completion date
        testFixture.SldLearnerData.Single().Delivery.OnProgramme.Single().CompletionDate = new DateTime(2020, 9, 15);
        testFixture.GetEarningEpisode().Instalments.Add(new Instalment
        {
            AcademicYear = 2021,
            DeliveryPeriod = 6,
            Amount = 3000,
            EpisodePriceKey = priceKey,
            InstalmentType = "Completion"
        });

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: 2021);

        // Assert
        var learningDelivery = testFixture.GetLearningDelivery(TestScenario.SimpleApprenticeship);
        var result = learningDelivery.LearningDeliveryPeriodisedValues.Single(x => x.AttributeName == "ProgrammeAimCompletionPayment");
        result.Period6.Should().Be(3000);
        result.Period1.Should().Be(0);
        result.Period5.Should().Be(0);
        result.Period7.Should().Be(0);
    }

    [Test]
    public async Task Then_ProgrammeAimCompletionPayment_IsOnlySetOnTheLatestStartedOnProgrammeDelivery()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship);
        var priceKey = testFixture.UnpagedLearningsResponse.Single().Episodes.Single().Prices.Last().Key;

        var onProgrammes = testFixture.SldLearnerData.Single().Delivery.OnProgramme;
        var firstDelivery = onProgrammes.Single();
        firstDelivery.AimSequenceNumber = 1;
        var secondDelivery = JsonSerializer.Deserialize<OnProgrammeRequestDetails>(JsonSerializer.Serialize(firstDelivery))!;
        secondDelivery.AimSequenceNumber = 2;
        secondDelivery.StartDate = new DateTime(2020, 10, 1);
        onProgrammes.Add(secondDelivery);

        testFixture.GetEarningEpisode().Instalments.Add(new Instalment
        {
            AcademicYear = 2021,
            DeliveryPeriod = 6,
            Amount = 3000,
            EpisodePriceKey = priceKey,
            InstalmentType = "Completion"
        });

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: 2021);

        // Assert
        testFixture.GetLearningDeliveryByAimSequenceNumber(1).LearningDeliveryPeriodisedValues
            .Single(x => x.AttributeName == "ProgrammeAimCompletionPayment").AllValuesAreSetToZero().Should().BeTrue();
        testFixture.GetLearningDeliveryByAimSequenceNumber(2).LearningDeliveryPeriodisedValues
            .Single(x => x.AttributeName == "ProgrammeAimCompletionPayment").Period6.Should().Be(3000);
    }

    [TestCase(TestScenario.SimpleApprenticeship)]
    [TestCase(TestScenario.ApprenticeshipWithPriceChange)]
    [TestCase(TestScenario.ApprenticeshipWithEnglish)]
    public async Task Then_ReturnsCorrectEnglishAndMathsValues(TestScenario scenario)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(scenario);

        // Act
        await testFixture.CallSubjectUnderTest();

        // Assert
        var learningDelivery = testFixture.GetLearningDelivery(scenario);

        if(scenario == TestScenario.ApprenticeshipWithEnglish)
        {
            var academicYearInstalments = GetAcademicYearInstalments(testFixture, scenario);

            var result = learningDelivery.LearningDeliveryPeriodisedValues.SingleOrDefault(x => x.AttributeName == "MathEngOnProgPayment");
            result.Should().NotBeNull();
            result.Period1.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 1)?.Amount).GetValueOrDefault());
            result.Period2.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 2)?.Amount).GetValueOrDefault());
            result.Period3.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 3)?.Amount).GetValueOrDefault());
            result.Period4.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 4)?.Amount).GetValueOrDefault());
            result.Period5.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 5)?.Amount).GetValueOrDefault());
            result.Period6.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 6)?.Amount).GetValueOrDefault());
            result.Period7.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 7)?.Amount).GetValueOrDefault());
            result.Period8.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 8)?.Amount).GetValueOrDefault());
            result.Period9.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 9)?.Amount).GetValueOrDefault());
            result.Period10.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 10)?.Amount).GetValueOrDefault());
            result.Period11.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 11)?.Amount).GetValueOrDefault());
            result.Period12.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 12)?.Amount).GetValueOrDefault());
        }
        else
        {
            learningDelivery.LearningDeliveryPeriodisedValues.Should()
                .Contain(x => x.AttributeName == "MathEngBalPayment" && x.AllValuesAreSetToZero());
            learningDelivery.LearningDeliveryPeriodisedValues.Should()
                .Contain(x => x.AttributeName == "MathEngOnProgPayment" && x.AllValuesAreSetToZero());
        }

    }

    [TestCase(TestScenario.SimpleApprenticeship)]
    [TestCase(TestScenario.ApprenticeshipWithPriceChange)]
    [TestCase(TestScenario.ApprenticeshipWithEnglish)]
    public async Task Then_ReturnsInstPerPeriodValues(TestScenario scenario)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(scenario);

        // Act
        await testFixture.CallSubjectUnderTest();

        // Assert
        testFixture.Result.Should().NotBeNull();

        var academicYearInstalments = GetAcademicYearInstalments(testFixture, scenario);

        var learningDelivery = testFixture.GetLearningDelivery(scenario);
        learningDelivery.LearningDeliveryPeriodisedValues.Should().NotBeNull();
        var result = learningDelivery.LearningDeliveryPeriodisedValues.SingleOrDefault(x => x.AttributeName == "InstPerPeriod");
        result.Should().NotBeNull();
        result.Period1.Should().Be(academicYearInstalments.Any(i => i.DeliveryPeriod == 1 && i.Amount != 0) ? 1 : 0);
        result.Period2.Should().Be(academicYearInstalments.Any(i => i.DeliveryPeriod == 2 && i.Amount != 0) ? 1 : 0);
        result.Period3.Should().Be(academicYearInstalments.Any(i => i.DeliveryPeriod == 3 && i.Amount != 0) ? 1 : 0);
        result.Period4.Should().Be(academicYearInstalments.Any(i => i.DeliveryPeriod == 4 && i.Amount != 0) ? 1 : 0);
        result.Period5.Should().Be(academicYearInstalments.Any(i => i.DeliveryPeriod == 5 && i.Amount != 0) ? 1 : 0);
        result.Period6.Should().Be(academicYearInstalments.Any(i => i.DeliveryPeriod == 6 && i.Amount != 0) ? 1 : 0);
        result.Period7.Should().Be(academicYearInstalments.Any(i => i.DeliveryPeriod == 7 && i.Amount != 0) ? 1 : 0);
        result.Period8.Should().Be(academicYearInstalments.Any(i => i.DeliveryPeriod == 8 && i.Amount != 0) ? 1 : 0);
        result.Period9.Should().Be(academicYearInstalments.Any(i => i.DeliveryPeriod == 9 && i.Amount != 0) ? 1 : 0);
        result.Period10.Should().Be(academicYearInstalments.Any(i => i.DeliveryPeriod == 10 && i.Amount != 0) ? 1 : 0);
        result.Period11.Should().Be(academicYearInstalments.Any(i => i.DeliveryPeriod == 11 && i.Amount != 0) ? 1 : 0);
        result.Period12.Should().Be(academicYearInstalments.Any(i => i.DeliveryPeriod == 12 && i.Amount != 0) ? 1 : 0);
    }

    [TestCase(TestScenario.SimpleApprenticeship)]
    [TestCase(TestScenario.ApprenticeshipWithPriceChange)]
    [TestCase(TestScenario.ApprenticeshipWithEnglish)]
    public async Task Then_ReturnsProgrammeAimOnProgPaymentValues(TestScenario scenario)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(scenario);

        // Act
        await testFixture.CallSubjectUnderTest();


        // Assert
        testFixture.Result.Should().NotBeNull();

        var apprenticeship = testFixture.UnpagedLearningsResponse.Single();

        var academicYearInstalments = GetAcademicYearInstalments(testFixture, scenario);

        var learningDelivery = testFixture.GetLearningDelivery(scenario);
        learningDelivery.LearningDeliveryPeriodisedValues.Should().NotBeNull();

        if (scenario == TestScenario.ApprenticeshipWithEnglish)
        {
            learningDelivery.LearningDeliveryPeriodisedValues.Should().Contain(x => x.AttributeName == "ProgrammeAimOnProgPayment" && x.AllValuesAreSetToZero());
            return;
        }

        var result = learningDelivery.LearningDeliveryPeriodisedValues.SingleOrDefault(x => x.AttributeName == "ProgrammeAimOnProgPayment");
        result.Should().NotBeNull();
        result.Period1.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 1)?.Amount).GetValueOrDefault());
        result.Period2.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 2)?.Amount).GetValueOrDefault());
        result.Period3.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 3)?.Amount).GetValueOrDefault());
        result.Period4.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 4)?.Amount).GetValueOrDefault());
        result.Period5.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 5)?.Amount).GetValueOrDefault());
        result.Period6.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 6)?.Amount).GetValueOrDefault());
        result.Period7.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 7)?.Amount).GetValueOrDefault());
        result.Period8.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 8)?.Amount).GetValueOrDefault());
        result.Period9.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 9)?.Amount).GetValueOrDefault());
        result.Period10.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 10)?.Amount).GetValueOrDefault());
        result.Period11.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 11)?.Amount).GetValueOrDefault());
        result.Period12.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 12)?.Amount).GetValueOrDefault());
    }

    [TestCase(TestScenario.SimpleApprenticeship)]
    [TestCase(TestScenario.ApprenticeshipWithPriceChange)]
    [TestCase(TestScenario.ApprenticeshipWithEnglish)]
    public async Task Then_ReturnsProgrammeAimProgFundIndMaxEmpContValues(TestScenario scenario)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(scenario);

        // Act
        await testFixture.CallSubjectUnderTest();


        // Assert
        testFixture.Result.Should().NotBeNull();

        var apprenticeship = testFixture.UnpagedLearningsResponse.Single();

        var academicYearInstalments = GetAcademicYearInstalments(testFixture, scenario);

        var learningDelivery = testFixture.GetLearningDelivery(scenario);
        learningDelivery.LearningDeliveryPeriodisedValues.Should().NotBeNull();

        if (scenario == TestScenario.ApprenticeshipWithEnglish)
        {
            learningDelivery.LearningDeliveryPeriodisedValues.Should().Contain(x => x.AttributeName == "ProgrammeAimProgFundIndMaxEmpCont" && x.AllValuesAreSetToZero());
            return;
        }

        var result = learningDelivery.LearningDeliveryPeriodisedValues.SingleOrDefault(x => x.AttributeName == "ProgrammeAimProgFundIndMaxEmpCont");
        result.Should().NotBeNull();

        var expectedCoInvestEmployerPercentage = 0.05m;

        result.Period1.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 1)?.Amount * expectedCoInvestEmployerPercentage).GetValueOrDefault());
        result.Period2.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 2)?.Amount * expectedCoInvestEmployerPercentage).GetValueOrDefault());
        result.Period3.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 3)?.Amount * expectedCoInvestEmployerPercentage).GetValueOrDefault());
        result.Period4.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 4)?.Amount * expectedCoInvestEmployerPercentage).GetValueOrDefault());
        result.Period5.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 5)?.Amount * expectedCoInvestEmployerPercentage).GetValueOrDefault());
        result.Period6.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 6)?.Amount * expectedCoInvestEmployerPercentage).GetValueOrDefault());
        result.Period7.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 7)?.Amount * expectedCoInvestEmployerPercentage).GetValueOrDefault());
        result.Period8.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 8)?.Amount * expectedCoInvestEmployerPercentage).GetValueOrDefault());
        result.Period9.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 9)?.Amount * expectedCoInvestEmployerPercentage).GetValueOrDefault());
        result.Period10.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 10)?.Amount * expectedCoInvestEmployerPercentage).GetValueOrDefault());
        result.Period11.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 11)?.Amount * expectedCoInvestEmployerPercentage).GetValueOrDefault());
        result.Period12.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 12)?.Amount * expectedCoInvestEmployerPercentage).GetValueOrDefault());
    }

    [TestCase(TestScenario.SimpleApprenticeship)]
    [TestCase(TestScenario.ApprenticeshipWithPriceChange)]
    [TestCase(TestScenario.ApprenticeshipWithEnglish)]
    public async Task Then_ReturnsProgrammeAimProgFundIndMinCoInvestValues(TestScenario scenario)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(scenario);

        // Act
        await testFixture.CallSubjectUnderTest();


        // Assert
        testFixture.Result.Should().NotBeNull();

        var apprenticeship = testFixture.UnpagedLearningsResponse.Single();

        var academicYearInstalments = GetAcademicYearInstalments(testFixture, scenario);

        var learningDelivery = testFixture.GetLearningDelivery(scenario);
        learningDelivery.LearningDeliveryPeriodisedValues.Should().NotBeNull();

        if (scenario == TestScenario.ApprenticeshipWithEnglish)
        {
            learningDelivery.LearningDeliveryPeriodisedValues.Should().Contain(x => x.AttributeName == "ProgrammeAimProgFundIndMaxEmpCont" && x.AllValuesAreSetToZero());
            return;
        }

        var result = learningDelivery.LearningDeliveryPeriodisedValues.SingleOrDefault(x => x.AttributeName == "ProgrammeAimProgFundIndMinCoInvest");
        result.Should().NotBeNull();

        var expectedCoInvestSfaPercentage = 0.95m;

        result.Period1.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 1)?.Amount * expectedCoInvestSfaPercentage).GetValueOrDefault());
        result.Period2.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 2)?.Amount * expectedCoInvestSfaPercentage).GetValueOrDefault());
        result.Period3.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 3)?.Amount * expectedCoInvestSfaPercentage).GetValueOrDefault());
        result.Period4.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 4)?.Amount * expectedCoInvestSfaPercentage).GetValueOrDefault());
        result.Period5.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 5)?.Amount * expectedCoInvestSfaPercentage).GetValueOrDefault());
        result.Period6.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 6)?.Amount * expectedCoInvestSfaPercentage).GetValueOrDefault());
        result.Period7.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 7)?.Amount * expectedCoInvestSfaPercentage).GetValueOrDefault());
        result.Period8.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 8)?.Amount * expectedCoInvestSfaPercentage).GetValueOrDefault());
        result.Period9.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 9)?.Amount * expectedCoInvestSfaPercentage).GetValueOrDefault());
        result.Period10.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 10)?.Amount * expectedCoInvestSfaPercentage).GetValueOrDefault());
        result.Period11.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 11)?.Amount * expectedCoInvestSfaPercentage).GetValueOrDefault());
        result.Period12.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 12)?.Amount * expectedCoInvestSfaPercentage).GetValueOrDefault());
    }

    [TestCase(TestScenario.SimpleApprenticeship)]
    [TestCase(TestScenario.ApprenticeshipWithPriceChange)]
    [TestCase(TestScenario.ApprenticeshipWithEnglish)]
    public async Task Then_ReturnsProgrammeAimTotProgFundValues(TestScenario scenario)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(scenario);

        // Act
        await testFixture.CallSubjectUnderTest();


        // Assert
        testFixture.Result.Should().NotBeNull();

        var apprenticeship = testFixture.UnpagedLearningsResponse.Single();

        var academicYearInstalments = GetAcademicYearInstalments(testFixture, scenario);

        var learningDelivery = testFixture.GetLearningDelivery(scenario);
        learningDelivery.LearningDeliveryPeriodisedValues.Should().NotBeNull();

        if (scenario == TestScenario.ApprenticeshipWithEnglish)
        {
            learningDelivery.LearningDeliveryPeriodisedValues.Should().Contain(x => x.AttributeName == "ProgrammeAimTotProgFund" && x.AllValuesAreSetToZero());
            return;
        }

        var result = learningDelivery.LearningDeliveryPeriodisedValues.SingleOrDefault(x => x.AttributeName == "ProgrammeAimTotProgFund");
        result.Should().NotBeNull();
        result.Period1.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 1)?.Amount).GetValueOrDefault());
        result.Period2.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 2)?.Amount).GetValueOrDefault());
        result.Period3.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 3)?.Amount).GetValueOrDefault());
        result.Period4.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 4)?.Amount).GetValueOrDefault());
        result.Period5.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 5)?.Amount).GetValueOrDefault());
        result.Period6.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 6)?.Amount).GetValueOrDefault());
        result.Period7.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 7)?.Amount).GetValueOrDefault());
        result.Period8.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 8)?.Amount).GetValueOrDefault());
        result.Period9.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 9)?.Amount).GetValueOrDefault());
        result.Period10.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 10)?.Amount).GetValueOrDefault());
        result.Period11.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 11)?.Amount).GetValueOrDefault());
        result.Period12.Should().Be((academicYearInstalments.SingleOrDefault(i => i.DeliveryPeriod == 12)?.Amount).GetValueOrDefault());
    }

    [TestCase(TestScenario.SimpleApprenticeship)]
    [TestCase(TestScenario.ApprenticeshipWithPriceChange)]
    [TestCase(TestScenario.ApprenticeshipWithEnglish)]
    public async Task Then_ReturnsLearnDelFirstProv1618PayValues(TestScenario scenario)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(scenario);

        // Act
        await testFixture.CallSubjectUnderTest();

        // Assert
        testFixture.Result.Should().NotBeNull();

        var learningDelivery = testFixture.GetLearningDelivery(scenario);
        learningDelivery.LearningDeliveryPeriodisedValues.Should().NotBeNull();
        var result = learningDelivery.LearningDeliveryPeriodisedValues.SingleOrDefault(x => x.AttributeName == "LearnDelFirstProv1618Pay");
        result.Should().NotBeNull();

        AdditionalPayment expectedIncentive = new AdditionalPayment { Amount = 0, DeliveryPeriod = 0 };

        if (scenario != TestScenario.ApprenticeshipWithEnglish)
        {
            var earningEpisode = testFixture.EarningsResponse.Apprenticeships.First().Episodes.Single();
            var providerIncentives = earningEpisode.AdditionalPayments.Where(x => x.AdditionalPaymentType == "ProviderIncentive").ToList();

            expectedIncentive = providerIncentives.FirstOrDefault();
            if (expectedIncentive == null || expectedIncentive.AcademicYear.ToString() != testFixture.CollectionCalendarResponse.AcademicYear)
            {
                expectedIncentive = new AdditionalPayment { Amount = 0, DeliveryPeriod = 0 };
            }
        }

        result.Period1.Should().Be((expectedIncentive?.DeliveryPeriod == 1 ? expectedIncentive.Amount : 0));
        result.Period2.Should().Be((expectedIncentive?.DeliveryPeriod == 2 ? expectedIncentive.Amount : 0));
        result.Period3.Should().Be((expectedIncentive?.DeliveryPeriod == 3 ? expectedIncentive.Amount : 0));
        result.Period4.Should().Be((expectedIncentive?.DeliveryPeriod == 4 ? expectedIncentive.Amount : 0));
        result.Period5.Should().Be((expectedIncentive?.DeliveryPeriod == 5 ? expectedIncentive.Amount : 0));
        result.Period6.Should().Be((expectedIncentive?.DeliveryPeriod == 6 ? expectedIncentive.Amount : 0));
        result.Period7.Should().Be((expectedIncentive?.DeliveryPeriod == 7 ? expectedIncentive.Amount : 0));
        result.Period8.Should().Be((expectedIncentive?.DeliveryPeriod == 8 ? expectedIncentive.Amount : 0));
        result.Period9.Should().Be((expectedIncentive?.DeliveryPeriod == 9 ? expectedIncentive.Amount : 0));
        result.Period10.Should().Be((expectedIncentive?.DeliveryPeriod == 10 ? expectedIncentive.Amount : 0));
        result.Period11.Should().Be((expectedIncentive?.DeliveryPeriod == 11 ? expectedIncentive.Amount : 0));
        result.Period12.Should().Be((expectedIncentive?.DeliveryPeriod == 12 ? expectedIncentive.Amount : 0));
    }

    [TestCase(TestScenario.SimpleApprenticeship)]
    [TestCase(TestScenario.ApprenticeshipWithPriceChange)]
    [TestCase(TestScenario.ApprenticeshipWithEnglish)]
    public async Task Then_ReturnsLearnDelSecondProv1618PayValues(TestScenario scenario)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(scenario);

        // Act
        await testFixture.CallSubjectUnderTest();

        // Assert
        testFixture.Result.Should().NotBeNull();

        var learningDelivery = testFixture.GetLearningDelivery(scenario);
        learningDelivery.LearningDeliveryPeriodisedValues.Should().NotBeNull();
        var result = learningDelivery.LearningDeliveryPeriodisedValues.SingleOrDefault(x => x.AttributeName == "LearnDelSecondProv1618Pay");
        result.Should().NotBeNull();

        AdditionalPayment expectedIncentive = new AdditionalPayment { Amount = 0, DeliveryPeriod = 0 };

        if (scenario != TestScenario.ApprenticeshipWithEnglish)
        {
            var earningEpisode = testFixture.GetEarningEpisode();
            var providerIncentives = earningEpisode.AdditionalPayments.Where(x => x.AdditionalPaymentType == "ProviderIncentive").ToList();

            expectedIncentive = providerIncentives.Skip(1).FirstOrDefault();
            if (expectedIncentive == null || expectedIncentive.AcademicYear.ToString() != testFixture.CollectionCalendarResponse.AcademicYear)
            {
                expectedIncentive = new AdditionalPayment { Amount = 0, DeliveryPeriod = 0 };
            }
        }

        result.Period1.Should().Be((expectedIncentive?.DeliveryPeriod == 1 ? expectedIncentive.Amount : 0));
        result.Period2.Should().Be((expectedIncentive?.DeliveryPeriod == 2 ? expectedIncentive.Amount : 0));
        result.Period3.Should().Be((expectedIncentive?.DeliveryPeriod == 3 ? expectedIncentive.Amount : 0));
        result.Period4.Should().Be((expectedIncentive?.DeliveryPeriod == 4 ? expectedIncentive.Amount : 0));
        result.Period5.Should().Be((expectedIncentive?.DeliveryPeriod == 5 ? expectedIncentive.Amount : 0));
        result.Period6.Should().Be((expectedIncentive?.DeliveryPeriod == 6 ? expectedIncentive.Amount : 0));
        result.Period7.Should().Be((expectedIncentive?.DeliveryPeriod == 7 ? expectedIncentive.Amount : 0));
        result.Period8.Should().Be((expectedIncentive?.DeliveryPeriod == 8 ? expectedIncentive.Amount : 0));
        result.Period9.Should().Be((expectedIncentive?.DeliveryPeriod == 9 ? expectedIncentive.Amount : 0));
        result.Period10.Should().Be((expectedIncentive?.DeliveryPeriod == 10 ? expectedIncentive.Amount : 0));
        result.Period11.Should().Be((expectedIncentive?.DeliveryPeriod == 11 ? expectedIncentive.Amount : 0));
        result.Period12.Should().Be((expectedIncentive?.DeliveryPeriod == 12 ? expectedIncentive.Amount : 0));
    }

    [TestCase(TestScenario.SimpleApprenticeship)]
    [TestCase(TestScenario.ApprenticeshipWithPriceChange)]
    [TestCase(TestScenario.ApprenticeshipWithEnglish)]
    public async Task Then_ReturnsLearnDelFirstEmp1618PayValues(TestScenario scenario)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(scenario);

        // Act
        await testFixture.CallSubjectUnderTest();

        // Assert
        testFixture.Result.Should().NotBeNull();

        var learningDelivery = testFixture.GetLearningDelivery(scenario);
        learningDelivery.LearningDeliveryPeriodisedValues.Should().NotBeNull();
        var result = learningDelivery.LearningDeliveryPeriodisedValues.SingleOrDefault(x => x.AttributeName == "LearnDelFirstEmp1618Pay");
        result.Should().NotBeNull();

        AdditionalPayment expectedIncentive = new AdditionalPayment { Amount = 0, DeliveryPeriod = 0 };

        if (scenario != TestScenario.ApprenticeshipWithEnglish)
        {
            var earningEpisode = testFixture.GetEarningEpisode();
            var employerIncentives = earningEpisode.AdditionalPayments.Where(x => x.AdditionalPaymentType == "EmployerIncentive").ToList();

            expectedIncentive = employerIncentives.FirstOrDefault();
            if (expectedIncentive == null || expectedIncentive.AcademicYear.ToString() != testFixture.CollectionCalendarResponse.AcademicYear)
            {
                expectedIncentive = new AdditionalPayment { Amount = 0, DeliveryPeriod = 0 };
            }
        }

        result.Period1.Should().Be((expectedIncentive?.DeliveryPeriod == 1 ? expectedIncentive?.Amount : 0));
        result.Period2.Should().Be((expectedIncentive?.DeliveryPeriod == 2 ? expectedIncentive?.Amount : 0));
        result.Period3.Should().Be((expectedIncentive?.DeliveryPeriod == 3 ? expectedIncentive?.Amount : 0));
        result.Period4.Should().Be((expectedIncentive?.DeliveryPeriod == 4 ? expectedIncentive?.Amount : 0));
        result.Period5.Should().Be((expectedIncentive?.DeliveryPeriod == 5 ? expectedIncentive?.Amount : 0));
        result.Period6.Should().Be((expectedIncentive?.DeliveryPeriod == 6 ? expectedIncentive?.Amount : 0));
        result.Period7.Should().Be((expectedIncentive?.DeliveryPeriod == 7 ? expectedIncentive?.Amount : 0));
        result.Period8.Should().Be((expectedIncentive?.DeliveryPeriod == 8 ? expectedIncentive?.Amount : 0));
        result.Period9.Should().Be((expectedIncentive?.DeliveryPeriod == 9 ? expectedIncentive?.Amount : 0));
        result.Period10.Should().Be((expectedIncentive?.DeliveryPeriod == 10 ? expectedIncentive?.Amount : 0));
        result.Period11.Should().Be((expectedIncentive?.DeliveryPeriod == 11 ? expectedIncentive?.Amount : 0));
        result.Period12.Should().Be((expectedIncentive?.DeliveryPeriod == 12 ? expectedIncentive?.Amount : 0));
    }

    [TestCase(TestScenario.SimpleApprenticeship)]
    [TestCase(TestScenario.ApprenticeshipWithPriceChange)]
    [TestCase(TestScenario.ApprenticeshipWithEnglish)]
    public async Task Then_ReturnsLearnDelSecondEmp1618PayValues(TestScenario scenario)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(scenario);

        // Act
        await testFixture.CallSubjectUnderTest();


        // Assert
        testFixture.Result.Should().NotBeNull();

        AdditionalPayment expectedIncentive = new AdditionalPayment { Amount = 0, DeliveryPeriod = 0 };

        if(scenario != TestScenario.ApprenticeshipWithEnglish)
        {
            var earningEpisode = testFixture.GetEarningEpisode();
            var employerIncentives = earningEpisode.AdditionalPayments.Where(x => x.AdditionalPaymentType == "EmployerIncentive").ToList();

            expectedIncentive = employerIncentives.Skip(1).FirstOrDefault();
            if (expectedIncentive == null || expectedIncentive.AcademicYear.ToString() != testFixture.CollectionCalendarResponse.AcademicYear)
            {
                expectedIncentive = new AdditionalPayment { Amount = 0, DeliveryPeriod = 0 };
            }
        }

        var learningDelivery = testFixture.GetLearningDelivery(scenario);
        learningDelivery.LearningDeliveryPeriodisedValues.Should().NotBeNull();
        var result = learningDelivery.LearningDeliveryPeriodisedValues.SingleOrDefault(x => x.AttributeName == "LearnDelSecondEmp1618Pay");
        result.Should().NotBeNull();

        result.Period1.Should().Be((expectedIncentive?.DeliveryPeriod == 1 ? expectedIncentive.Amount : 0));
        result.Period2.Should().Be((expectedIncentive?.DeliveryPeriod == 2 ? expectedIncentive.Amount : 0));
        result.Period3.Should().Be((expectedIncentive?.DeliveryPeriod == 3 ? expectedIncentive.Amount : 0));
        result.Period4.Should().Be((expectedIncentive?.DeliveryPeriod == 4 ? expectedIncentive.Amount : 0));
        result.Period5.Should().Be((expectedIncentive?.DeliveryPeriod == 5 ? expectedIncentive.Amount : 0));
        result.Period6.Should().Be((expectedIncentive?.DeliveryPeriod == 6 ? expectedIncentive.Amount : 0));
        result.Period7.Should().Be((expectedIncentive?.DeliveryPeriod == 7 ? expectedIncentive.Amount : 0));
        result.Period8.Should().Be((expectedIncentive?.DeliveryPeriod == 8 ? expectedIncentive.Amount : 0));
        result.Period9.Should().Be((expectedIncentive?.DeliveryPeriod == 9 ? expectedIncentive.Amount : 0));
        result.Period10.Should().Be((expectedIncentive?.DeliveryPeriod == 10 ? expectedIncentive.Amount : 0));
        result.Period11.Should().Be((expectedIncentive?.DeliveryPeriod == 11 ? expectedIncentive.Amount : 0));
        result.Period12.Should().Be((expectedIncentive?.DeliveryPeriod == 12 ? expectedIncentive.Amount : 0));
    }

    // Learner from FLP-2184: starts 2025-08-14 aged 17, second incentive due 2026-08-13 (2627-R01),
    // with the on programme delivery ending later in August 2026
    [TestCase("2026-08-15", "2026-08-19", null, null, TestName = "SecondIncentive_IsReported_WhenCompletedInSameMonthAfterDueDate")]
    [TestCase("2026-09-30", null, "2026-08-14", null, TestName = "SecondIncentive_IsReported_WhenPausedInSameMonthAfterDueDate")]
    [TestCase("2026-08-15", null, null, "2026-08-14", TestName = "SecondIncentive_IsReported_WhenWithdrawnAfterDueDateAndExpectedEndInSameMonth")]
    public async Task Then_SecondIncentive_IsReported_WhenDeliveryEndsInSameMonthAfterDueDate(
        string expectedEndDate, string? completionDate, string? pauseDate, string? withdrawalDate)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship, context =>
            ConfigureSecondIncentiveLearner(context, DateTime.Parse(expectedEndDate), ParseDate(completionDate), ParseDate(pauseDate), ParseDate(withdrawalDate)));

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: 2627);

        // Assert
        var learningDelivery = testFixture.GetLearningDeliveryByAimSequenceNumber(1);
        AssertIncentiveOnlyInPeriod(learningDelivery, PeriodisedAttributes.LearnDelSecondEmp1618Pay, 1, 500);
        AssertIncentiveOnlyInPeriod(learningDelivery, PeriodisedAttributes.LearnDelSecondProv1618Pay, 1, 500);

        var priceEpisode = testFixture.Result!.Items!.Single().PriceEpisodes.Single();
        priceEpisode.PriceEpisodePeriodisedValues.Single(x => x.AttributeName == PeriodisedAttributes.PriceEpisodeSecondEmp1618Pay).Period1.Should().Be(500);
        priceEpisode.PriceEpisodePeriodisedValues.Single(x => x.AttributeName == PeriodisedAttributes.PriceEpisodeSecondProv1618Pay).Period1.Should().Be(500);
    }

    [Test]
    public async Task Then_SecondIncentive_IsNotReported_WhenDueAfterDeliveryEndDate()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship, context =>
            ConfigureSecondIncentiveLearner(context, new DateTime(2026, 8, 15), completionDate: new DateTime(2026, 8, 12)));

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: 2627);

        // Assert
        var learningDelivery = testFixture.GetLearningDeliveryByAimSequenceNumber(1);
        learningDelivery.LearningDeliveryPeriodisedValues.Single(x => x.AttributeName == PeriodisedAttributes.LearnDelSecondEmp1618Pay).AllValuesAreSetToZero().Should().BeTrue();
        learningDelivery.LearningDeliveryPeriodisedValues.Single(x => x.AttributeName == PeriodisedAttributes.LearnDelSecondProv1618Pay).AllValuesAreSetToZero().Should().BeTrue();
    }

    [Test]
    public async Task Then_FirstIncentive_IsReported_WhenSecondIncentiveIsDueInSameMonthAsDeliveryEnd()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.SimpleApprenticeship, context =>
            ConfigureSecondIncentiveLearner(context, new DateTime(2026, 8, 15), completionDate: new DateTime(2026, 8, 19)));

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: 2526);

        // Assert
        var learningDelivery = testFixture.GetLearningDeliveryByAimSequenceNumber(1);
        AssertIncentiveOnlyInPeriod(learningDelivery, PeriodisedAttributes.LearnDelFirstEmp1618Pay, 4, 500);
        AssertIncentiveOnlyInPeriod(learningDelivery, PeriodisedAttributes.LearnDelFirstProv1618Pay, 4, 500);
        learningDelivery.LearningDeliveryPeriodisedValues.Single(x => x.AttributeName == PeriodisedAttributes.LearnDelSecondEmp1618Pay).AllValuesAreSetToZero().Should().BeTrue();
        learningDelivery.LearningDeliveryPeriodisedValues.Single(x => x.AttributeName == PeriodisedAttributes.LearnDelSecondProv1618Pay).AllValuesAreSetToZero().Should().BeTrue();
    }

    private static void ConfigureSecondIncentiveLearner(Fm36TestContext context, DateTime expectedEndDate,
        DateTime? completionDate = null, DateTime? pauseDate = null, DateTime? withdrawalDate = null)
    {
        var testLearner = context.TestLearners.Single();
        testLearner.ClearProgrammes();
        testLearner.AddProgramme(
            ageAtStart: 17,
            startDate: new DateTime(2025, 8, 14),
            endDate: expectedEndDate,
            trainingPrice: 3101,
            endpointAssessmentPrice: 399);

        var onProgramme = testLearner.UpdateLearnerRequest.Delivery.OnProgramme.Single();
        onProgramme.CompletionDate = completionDate;
        onProgramme.PauseDate = pauseDate;
        onProgramme.WithdrawalDate = withdrawalDate;

        testLearner.AdditionalPayments = new List<AdditionalPayment>
        {
            new AdditionalPayment { AcademicYear = 2526, DeliveryPeriod = 4, Amount = 500, AdditionalPaymentType = AdditionalPaymentsTypes.ProviderIncentive, DueDate = new DateTime(2025, 11, 11) },
            new AdditionalPayment { AcademicYear = 2526, DeliveryPeriod = 4, Amount = 500, AdditionalPaymentType = AdditionalPaymentsTypes.EmployerIncentive, DueDate = new DateTime(2025, 11, 11) },
            new AdditionalPayment { AcademicYear = 2627, DeliveryPeriod = 1, Amount = 500, AdditionalPaymentType = AdditionalPaymentsTypes.ProviderIncentive, DueDate = new DateTime(2026, 8, 13) },
            new AdditionalPayment { AcademicYear = 2627, DeliveryPeriod = 1, Amount = 500, AdditionalPaymentType = AdditionalPaymentsTypes.EmployerIncentive, DueDate = new DateTime(2026, 8, 13) },
        };
    }

    private static DateTime? ParseDate(string? date) => date == null ? null : DateTime.Parse(date);

    private static void AssertIncentiveOnlyInPeriod(
        DC.ILR.FundingService.FM36.FundingOutput.Model.Output.LearningDelivery learningDelivery, string attributeName, int period, decimal amount)
    {
        var result = learningDelivery.LearningDeliveryPeriodisedValues.Single(x => x.AttributeName == attributeName);
        var values = new[] { result.Period1, result.Period2, result.Period3, result.Period4, result.Period5, result.Period6,
            result.Period7, result.Period8, result.Period9, result.Period10, result.Period11, result.Period12 };

        for (var i = 1; i <= 12; i++)
        {
            values[i - 1].Should().Be(i == period ? amount : 0, $"{attributeName} period {i}");
        }
    }

    [TestCase(TestScenario.SimpleApprenticeship)]
    [TestCase(TestScenario.ApprenticeshipWithPriceChange)]
    [TestCase(TestScenario.ApprenticeshipWithEnglish)]
    public async Task Then_ReturnsLearningSupportValues(TestScenario scenario)
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(scenario);

        // Act
        await testFixture.CallSubjectUnderTest();

        //Assert
        var learningDelivery = testFixture.GetLearningDelivery(scenario);

        List<AdditionalPayment> expectedLearningSupport;

        if (scenario == TestScenario.ApprenticeshipWithEnglish)
        {
            expectedLearningSupport = new List<AdditionalPayment>(); // In this test scenario, the learning support payments have no LearnAimRef
                                                                     // so they belong to the onprogramme aim, not English and maths.
                                                                     // Payments belonging to English and maths courses are covered
                                                                     // in separate test scenarios
        }
        else
        {
            expectedLearningSupport = testFixture.EarningsResponse.Apprenticeships.First()
                .Episodes.First()
                .AdditionalPayments.Where(x =>
                    x.AdditionalPaymentType == AdditionalPaymentsTypes.LearningSupport &&
                    x.AcademicYear == short.Parse(testFixture.CollectionCalendarResponse.AcademicYear))
                .ToList();
        }


        AssertLearningSupport(learningDelivery, expectedLearningSupport);
    }

    // First Learning support complex scenario
    // Payments without a LearnAimRef are assigned to the onprogramme aim
    // Payments with Maths' LearnAimRef are assigned to the Maths course
    [Test]
    public async Task Then_ReturnsLearningSupportValues_WhenLearningSupportAfterOnProgrammeAndEnglishDelivery()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.LearningSupportComplexScenario);

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: 2021);

        //Assert
        var apprenticeship = testFixture.UnpagedLearningsResponse.Single();
        var onPrgrammeLearningDelivery = testFixture.GetLearningDeliveryByAimSequenceNumber(1); //StartDate: 2020-1-1 EndDate: 2021-1-31
        var englishLearningDelivery = testFixture.GetLearningDeliveryByAimSequenceNumber(2); //StartDate: 2020-9-1 EndDate: 2021-1-31
        var mathsLearningDelivery = testFixture.GetLearningDeliveryByAimSequenceNumber(3); //StartDate: 2020-12-1 EndDate: 2021-4-30

        AssertLearningSupport(onPrgrammeLearningDelivery, new List<AdditionalPayment>
        {
            new AdditionalPayment {DeliveryPeriod = 3, Amount = 150 },
            new AdditionalPayment {DeliveryPeriod = 4, Amount = 150 },
            new AdditionalPayment {DeliveryPeriod = 5, Amount = 150 },
        });

        AssertLearningSupport(englishLearningDelivery, new List<AdditionalPayment>());

        AssertLearningSupport(mathsLearningDelivery, new List<AdditionalPayment>
        {
            new AdditionalPayment {DeliveryPeriod = 7, Amount = 150 },
            new AdditionalPayment {DeliveryPeriod = 8, Amount = 150 },
            new AdditionalPayment {DeliveryPeriod = 9, Amount = 150 },
        });
    }

    // Second Learning support complex scenario
    // Payments with English's LearnAimRef are assigned to the English course
    [Test]
    public async Task Then_ReturnsLearningSupportValues_WhenLearningSupportAfterOnProgrammeAndEnglishDelivery_AssignedToEnglish()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.LearningSupportComplexScenario, textContext =>
        {
            var testLearner = textContext.TestLearners.First();
            var learner = testLearner.UpdateLearnerRequest;

            var english = learner.Delivery.EnglishAndMaths.Where(x=>x.AimSequenceNumber == 2).Single();
            english.StartDate = new DateTime(2020, 9, 1);
            english.EndDate = new DateTime(2021, 4, 30);

            foreach (var payment in testLearner.AdditionalPayments.Where(x => x.LearnAimRef == "MAT001"))
            {
                payment.LearnAimRef = "ENG001";
            }
        });

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: 2021);

        //Assert
        var apprenticeship = testFixture.UnpagedLearningsResponse.Single();
        var onPrgrammeLearningDelivery = testFixture.GetLearningDeliveryByAimSequenceNumber(1); //StartDate: 2020-1-1 EndDate: 2021-1-31
        var englishLearningDelivery = testFixture.GetLearningDeliveryByAimSequenceNumber(2); //StartDate: 2020-9-1 EndDate:2021-4-30
        var mathsLearningDelivery = testFixture.GetLearningDeliveryByAimSequenceNumber(3); //StartDate: 2020-12-1 EndDate: 2021-4-30

        AssertLearningSupport(onPrgrammeLearningDelivery, new List<AdditionalPayment>
        {
            new AdditionalPayment {DeliveryPeriod = 3, Amount = 150 },
            new AdditionalPayment {DeliveryPeriod = 4, Amount = 150 },
            new AdditionalPayment {DeliveryPeriod = 5, Amount = 150 },
        });

        AssertLearningSupport(englishLearningDelivery, new List<AdditionalPayment>
        {
            new AdditionalPayment {DeliveryPeriod = 7, Amount = 150 },
            new AdditionalPayment {DeliveryPeriod = 8, Amount = 150 },
            new AdditionalPayment {DeliveryPeriod = 9, Amount = 150 },
        });

        AssertLearningSupport(mathsLearningDelivery, new List<AdditionalPayment>());
    }

    // Learning support for the onprogramme aim and each English and Maths course are shown on their own aim, whereas
    // PriceEpisodeLSFCash only includes the learning support from the onprogramme aim
    [Test]
    public async Task Then_ReturnsLearningSupportValues_PerAim_AndPriceEpisodeLSFCashIncludesOnlyOnProgrammeAim()
    {
        // Arrange
        var testFixture = new GetFm36QueryTestFixture(TestScenario.LearningSupportComplexScenario, textContext =>
        {
            // One learning support payment per period (onprogramme, English, Maths)
            textContext.TestLearners.First().AdditionalPayments = new List<AdditionalPayment>
            {
                new AdditionalPayment{ AcademicYear = 2021, DeliveryPeriod = 3, Amount = 150, AdditionalPaymentType = "LearningSupport", DueDate = new DateTime(2020, 10, 30) },
                new AdditionalPayment{ AcademicYear = 2021, DeliveryPeriod = 4, Amount = 150, AdditionalPaymentType = "LearningSupport", DueDate = new DateTime(2020, 11, 30), LearnAimRef = "ENG001" },
                new AdditionalPayment{ AcademicYear = 2021, DeliveryPeriod = 5, Amount = 150, AdditionalPaymentType = "LearningSupport", DueDate = new DateTime(2020, 12, 30), LearnAimRef = "MAT001" },
            };
        });

        // Act
        await testFixture.CallSubjectUnderTest(collectionYear: 2021);

        //Assert
        AssertLearningSupport(testFixture.GetLearningDeliveryByAimSequenceNumber(1), new List<AdditionalPayment> { new AdditionalPayment { DeliveryPeriod = 3, Amount = 150 } });
        AssertLearningSupport(testFixture.GetLearningDeliveryByAimSequenceNumber(2), new List<AdditionalPayment> { new AdditionalPayment { DeliveryPeriod = 4, Amount = 150 } });
        AssertLearningSupport(testFixture.GetLearningDeliveryByAimSequenceNumber(3), new List<AdditionalPayment> { new AdditionalPayment { DeliveryPeriod = 5, Amount = 150 } });

        var priceEpisode = testFixture.Result!.Items!.Single().PriceEpisodes.Single();
        var priceEpisodeLsfCash = priceEpisode.PriceEpisodePeriodisedValues.Single(x => x.AttributeName == PeriodisedAttributes.PriceEpisodeLSFCash);
        priceEpisodeLsfCash.Period3.Should().Be(150);
        priceEpisodeLsfCash.Period4.Should().Be(0);
        priceEpisodeLsfCash.Period5.Should().Be(0);
    }

    private void AssertLearningSupport(
        DC.ILR.FundingService.FM36.FundingOutput.Model.Output.LearningDelivery learningDelivery, List<AdditionalPayment> expectedLearningSupport)
    {

        var valueResult = learningDelivery.LearningDeliveryPeriodisedValues.Single(x => x.AttributeName == PeriodisedAttributes.LearnSuppFundCash);
        valueResult.Period1.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 1)?.Amount ?? 0);
        valueResult.Period2.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 2)?.Amount ?? 0);
        valueResult.Period3.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 3)?.Amount ?? 0);
        valueResult.Period4.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 4)?.Amount ?? 0);
        valueResult.Period5.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 5)?.Amount ?? 0);
        valueResult.Period6.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 6)?.Amount ?? 0);
        valueResult.Period7.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 7)?.Amount ?? 0);
        valueResult.Period8.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 8)?.Amount ?? 0);
        valueResult.Period9.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 9)?.Amount ?? 0);
        valueResult.Period10.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 10)?.Amount ?? 0);
        valueResult.Period11.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 11)?.Amount ?? 0);
        valueResult.Period12.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 12)?.Amount ?? 0);

        var indicatorResult = learningDelivery.LearningDeliveryPeriodisedValues.Single(x => x.AttributeName == PeriodisedAttributes.LearnSuppFund);
        indicatorResult.Period1.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 1)?.Amount > 0 ? 1 : 0);
        indicatorResult.Period2.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 2)?.Amount > 0 ? 1 : 0);
        indicatorResult.Period3.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 3)?.Amount > 0 ? 1 : 0);
        indicatorResult.Period4.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 4)?.Amount > 0 ? 1 : 0);
        indicatorResult.Period5.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 5)?.Amount > 0 ? 1 : 0);
        indicatorResult.Period6.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 6)?.Amount > 0 ? 1 : 0);
        indicatorResult.Period7.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 7)?.Amount > 0 ? 1 : 0);
        indicatorResult.Period8.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 8)?.Amount > 0 ? 1 : 0);
        indicatorResult.Period9.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 9)?.Amount > 0 ? 1 : 0);
        indicatorResult.Period10.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 10)?.Amount > 0 ? 1 : 0);
        indicatorResult.Period11.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 11)?.Amount > 0 ? 1 : 0);
        indicatorResult.Period12.Should().Be(expectedLearningSupport.SingleOrDefault(x => x.DeliveryPeriod == 12)?.Amount > 0 ? 1 : 0);
    }

    private static List<IInstalment> GetAcademicYearInstalments(GetFm36QueryTestFixture testFixture, TestScenario scenario)
    {
        var earningEpisode = testFixture.GetEarningEpisode();
        if (scenario == TestScenario.ApprenticeshipWithEnglish)
        {
            return earningEpisode.EnglishAndMaths.Single().Instalments.Where(x => x.AcademicYear == short.Parse(testFixture.CollectionCalendarResponse.AcademicYear)).ToList<IInstalment>();
        }
        else
        {
            return earningEpisode.Instalments.Where(x => x.AcademicYear == short.Parse(testFixture.CollectionCalendarResponse.AcademicYear)).ToList<IInstalment>();
        }
    }
    
}