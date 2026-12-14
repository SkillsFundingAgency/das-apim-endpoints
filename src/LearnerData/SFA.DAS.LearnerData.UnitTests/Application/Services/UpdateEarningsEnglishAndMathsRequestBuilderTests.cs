using AutoFixture;
using SFA.DAS.LearnerData.Application.UpdateLearner;
using SFA.DAS.LearnerData.Requests;
using SFA.DAS.LearnerData.Requests.EarningsInner;
using SFA.DAS.LearnerData.Requests.LearningInner;
using SFA.DAS.LearnerData.Responses.LearningInner;
using SFA.DAS.LearnerData.Services;

namespace SFA.DAS.LearnerData.UnitTests.Application.Services;

[TestFixture]
public class UpdateEarningsEnglishAndMathsRequestBuilderTests
{
    private readonly IFixture _fixture = new Fixture().Customize(new JsonNodeCustomization());
    private UpdateEarningsEnglishAndMathsRequestBuilder _sut;

    [SetUp]
    public void SetUp()
    {
        _sut = new UpdateEarningsEnglishAndMathsRequestBuilder();
    }

    [Test]
    public void Build_Should_Map_EnglishAndMathsItems_And_LearningKey()
    {
        // Arrange
        var learnAimRef = _fixture.Create<string>();
        var command = _fixture.Create<UpdateLearnerCommand>();
        command.UpdateLearnerRequest.Delivery.EnglishAndMaths.ForEach(x =>
        {
            x.LearnAimRef = learnAimRef;
            x.CompletionDate = null;
            x.WithdrawalDate = null;
            x.PauseDate = x.PauseDate;
            x.EndDate = x.PauseDate.Value.AddDays(30);
        });
        var putRequest = _fixture.Create<UpdateLearningApiPutRequest>();
        putRequest.Data.EnglishAndMathsCourses.ForEach(x => x.LearnAimRef = learnAimRef);
        var response = _fixture.Create<UpdateLearnerApiPutResponse>();

        // Act
        var result = _sut.Build(command, response, putRequest);

        // Assert
        var expectedItems = putRequest.Data.EnglishAndMathsCourses.Select(x => new EnglishAndMathsItem
        {
            StartDate = x.StartDate,
            EndDate = x.PlannedEndDate,
            Course = x.Course,
            LearnAimRef = x.LearnAimRef,
            Amount = x.Amount,
            WithdrawalDate = x.WithdrawalDate,
            CombinedFundingAdjustmentPercentage = x.CombinedFundingAdjustmentPercentage,
            CompletionDate = x.CompletionDate,
            PauseDate = x.PauseDate,
            PeriodsInLearning = command.UpdateLearnerRequest.Delivery.EnglishAndMaths.Where(e => e.LearnAimRef == x.LearnAimRef)
                .Select(y => new PeriodInLearningItem
                {
                    StartDate = y.StartDate,
                    EndDate = y.CompletionDate ?? y.PauseDate ?? y.WithdrawalDate,
                    OriginalExpectedEndDate = y.EndDate
                })
                .OrderBy(p => p.StartDate)
                .ToList(),
            LearningSupport = x.LearningSupport
        }).ToList();

        result.PutUrl.Should().Be($"learning/{response.LearningKey}/english-and-maths");
        result.Data.EnglishAndMaths.Should().BeEquivalentTo(expectedItems);
    }

    [Test]
    public void Build_From_CreateLearnerRequest_Should_Map_EnglishAndMathsItems_And_LearningKey()
    {
        // Arrange
        var learnAimRef = _fixture.Create<string>();
        var learningKey = Guid.NewGuid();
        var createLearnerRequest = _fixture.Create<CreateLearnerRequest>();
        createLearnerRequest.Delivery.EnglishAndMaths.ForEach(x =>
        {
            x.LearnAimRef = learnAimRef;
            x.CompletionDate = null;
            x.WithdrawalDate = null;
            x.EndDate = x.PauseDate!.Value.AddDays(30);
        });
        var requestBody = _fixture.Create<UpdateLearningRequestBody>();
        requestBody.EnglishAndMathsCourses.ForEach(x => x.LearnAimRef = learnAimRef);

        // Act
        var result = _sut.Build(learningKey, createLearnerRequest, requestBody);

        // Assert
        var expectedItems = requestBody.EnglishAndMathsCourses.Select(x => new EnglishAndMathsItem
        {
            StartDate = x.StartDate,
            EndDate = x.PlannedEndDate,
            Course = x.Course,
            LearnAimRef = x.LearnAimRef,
            Amount = x.Amount,
            WithdrawalDate = x.WithdrawalDate,
            CombinedFundingAdjustmentPercentage = x.CombinedFundingAdjustmentPercentage,
            CompletionDate = x.CompletionDate,
            PauseDate = x.PauseDate,
            PeriodsInLearning = createLearnerRequest.Delivery.EnglishAndMaths
                .DistinctBy(y => y.StartDate)
                .Select(y => new PeriodInLearningItem
                {
                    StartDate = y.StartDate,
                    EndDate = y.CompletionDate ?? y.PauseDate ?? y.WithdrawalDate,
                    OriginalExpectedEndDate = y.EndDate
                })
                .OrderBy(p => p.StartDate)
                .ToList(),
            LearningSupport = x.LearningSupport
        }).ToList();

        result.PutUrl.Should().Be($"learning/{learningKey}/english-and-maths");
        result.Data.EnglishAndMaths.Should().BeEquivalentTo(expectedItems);
    }

    [Test]
    public void Build_From_CreateLearnerRequest_Should_Map_No_PeriodsInLearning_When_EnglishAndMaths_Is_Null()
    {
        // Arrange
        var createLearnerRequest = _fixture.Create<CreateLearnerRequest>();
        createLearnerRequest.Delivery.EnglishAndMaths = null!;
        var requestBody = _fixture.Create<UpdateLearningRequestBody>();

        // Act
        var result = _sut.Build(Guid.NewGuid(), createLearnerRequest, requestBody);

        // Assert
        result.Data.EnglishAndMaths.Should().HaveCount(requestBody.EnglishAndMathsCourses.Count);
        result.Data.EnglishAndMaths.Should().OnlyContain(x => x.PeriodsInLearning.Count == 0);
    }

    [Test]
    public void Build_Should_Deduplicate_EnglishAndMaths_With_Same_StartDate()
    {
        // Arrange
        var learnAimRef = _fixture.Create<string>();
        var sharedStartDate = new DateTime(2026, 4, 1);
        var endDate = new DateTime(2028, 3, 31);

        var command = _fixture.Create<UpdateLearnerCommand>();
        command.UpdateLearnerRequest.Delivery.EnglishAndMaths = new List<MathsAndEnglish>
        {
            new() { LearnAimRef = learnAimRef, StartDate = sharedStartDate, EndDate = endDate, CompletionDate = null, WithdrawalDate = null, PauseDate = null },
            new() { LearnAimRef = learnAimRef, StartDate = sharedStartDate, EndDate = endDate, CompletionDate = null, WithdrawalDate = null, PauseDate = null }
        };

        var putRequest = _fixture.Create<UpdateLearningApiPutRequest>();
        putRequest.Data.EnglishAndMathsCourses = new List<MathsAndEnglishDetails>
        {
            new() { LearnAimRef = learnAimRef, StartDate = sharedStartDate, PlannedEndDate = endDate }
        };

        var response = _fixture.Create<UpdateLearnerApiPutResponse>();

        // Act
        var result = _sut.Build(command, response, putRequest);

        // Assert
        var periods = result.Data.EnglishAndMaths.Single().PeriodsInLearning;
        periods.Should().HaveCount(1);
        periods.Single().StartDate.Should().Be(sharedStartDate);
    }
}