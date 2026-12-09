using SFA.DAS.LearnerData.Application.UpdateLearner;
using SFA.DAS.LearnerData.Requests;
using SFA.DAS.LearnerData.Requests.EarningsInner;
using SFA.DAS.LearnerData.Requests.LearningInner;
using SFA.DAS.LearnerData.Responses.LearningInner;

namespace SFA.DAS.LearnerData.Services;

public interface IUpdateEarningsEnglishAndMathsRequestBuilder
{
    UpdateEnglishAndMathsApiPutRequest Build(UpdateLearnerCommand command, UpdateLearnerApiPutResponse learningApiPutResponse, UpdateLearningApiPutRequest putRequest);
    UpdateEnglishAndMathsApiPutRequest Build(Guid learningKey, CreateLearnerRequest createLearnerRequest, UpdateLearningRequestBody requestBody);
}

public class UpdateEarningsEnglishAndMathsRequestBuilder : IUpdateEarningsEnglishAndMathsRequestBuilder
{
    public UpdateEnglishAndMathsApiPutRequest Build(UpdateLearnerCommand command,
        UpdateLearnerApiPutResponse learningApiPutResponse, UpdateLearningApiPutRequest putRequest)
    {
        return BuildInternal(learningApiPutResponse.LearningKey, command.UpdateLearnerRequest.Delivery.EnglishAndMaths, putRequest.Data);
    }

    public UpdateEnglishAndMathsApiPutRequest Build(Guid learningKey, CreateLearnerRequest createLearnerRequest, UpdateLearningRequestBody requestBody)
    {
        return BuildInternal(learningKey, createLearnerRequest.Delivery.EnglishAndMaths, requestBody);
    }

    private static UpdateEnglishAndMathsApiPutRequest BuildInternal(Guid learningKey, List<MathsAndEnglish>? englishAndMaths, UpdateLearningRequestBody requestBody)
    {
        var body = new UpdateEnglishAndMathsRequest
        {
            EnglishAndMaths = requestBody.EnglishAndMathsCourses.Select(x => new EnglishAndMathsItem
            {
                StartDate = x.StartDate,
                EndDate = x.PlannedEndDate,
                LearnAimRef = x.LearnAimRef,
                Course = x.Course,
                Amount = x.Amount,
                CombinedFundingAdjustmentPercentage = x.CombinedFundingAdjustmentPercentage,
                PauseDate = x.PauseDate,
                WithdrawalDate = x.WithdrawalDate,
                CompletionDate = x.CompletionDate,
                PeriodsInLearning = GetPeriodsInLearning(x.LearnAimRef, englishAndMaths ?? []),
                LearningSupport = x.LearningSupport
            }).ToList()
        };

        return new UpdateEnglishAndMathsApiPutRequest(learningKey, body);
    }

    private static List<PeriodInLearningItem> GetPeriodsInLearning(string learnAimRef, List<MathsAndEnglish> englishAndMaths)
    {
        var periodsInLearning = new List<PeriodInLearningItem>();

        var matchingEnglishAndMaths =
            englishAndMaths
                .Where(x => x.LearnAimRef == learnAimRef)
                .DistinctBy(x => x.StartDate);

        foreach (var mathsAndEnglish in matchingEnglishAndMaths)
        {
            var endDate = mathsAndEnglish.CompletionDate
                          ?? mathsAndEnglish.PauseDate
                          ?? mathsAndEnglish.WithdrawalDate;

            periodsInLearning.Add(new PeriodInLearningItem
            {
                StartDate = mathsAndEnglish.StartDate,
                EndDate = endDate,
                OriginalExpectedEndDate = mathsAndEnglish.EndDate
            });
        }

        return periodsInLearning.OrderBy(x => x.StartDate).ToList();
    }
}
