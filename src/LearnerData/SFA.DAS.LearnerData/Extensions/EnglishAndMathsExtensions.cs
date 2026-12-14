using SFA.DAS.LearnerData.Requests;

namespace SFA.DAS.LearnerData.Extensions;

public static class EnglishAndMathsExtensions
{
    /// <summary>
    /// When the apprenticeship is withdrawn, its English and Maths courses are withdrawn on the same date, exactly as if
    /// SLD had withdrawn them. A course is left as it is when it was completed or withdrawn on or before the apprenticeship
    /// withdrawal date, otherwise its latest aim is given the apprenticeship withdrawal date and any completion is cleared.
    /// This must be applied after the learner has been cached, so the cached ILR (used for FM36) is left as SLD sent it.
    /// </summary>
    public static void ApplyApprenticeshipWithdrawal(this List<MathsAndEnglish>? englishAndMaths, List<OnProgrammeRequestDetails> onProgramme)
    {
        if (englishAndMaths == null || englishAndMaths.Count == 0)
        {
            return;
        }

        var apprenticeshipWithdrawalDate = onProgramme.GetFirstApprenticeshipOnProgrammes().LastOrDefault()?.WithdrawalDate;

        if (!apprenticeshipWithdrawalDate.HasValue)
        {
            return;
        }

        var latestAims = englishAndMaths
            .GroupBy(x => x.LearnAimRef)
            .Select(course => course.OrderBy(x => x.StartDate).Last());

        foreach (var latestAim in latestAims)
        {
            if (latestAim.CompletionDate <= apprenticeshipWithdrawalDate || latestAim.WithdrawalDate <= apprenticeshipWithdrawalDate)
            {
                continue;
            }

            latestAim.WithdrawalDate = apprenticeshipWithdrawalDate;
            latestAim.CompletionDate = null;
        }
    }
}
