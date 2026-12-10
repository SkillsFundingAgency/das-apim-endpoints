using FluentAssertions;
using NUnit.Framework;
using SFA.DAS.LearnerData.Extensions;
using SFA.DAS.LearnerData.Requests;

namespace SFA.DAS.LearnerData.UnitTests.Extensions;

[TestFixture]
public class EnglishAndMathsExtensionsTests
{
    private static readonly DateTime ApprenticeshipStartDate = new(2026, 10, 1);
    private static readonly DateTime ApprenticeshipWithdrawalDate = new(2027, 2, 10);

    [Test]
    public void When_The_Apprenticeship_Is_Not_Withdrawn_Then_EnglishAndMaths_Is_Unchanged()
    {
        var course = BuildCourse("ENG", new DateTime(2026, 10, 1), new DateTime(2027, 5, 15));
        var englishAndMaths = new List<MathsAndEnglish> { course };

        englishAndMaths.ApplyApprenticeshipWithdrawal([BuildOnProgramme(withdrawalDate: null)]);

        course.WithdrawalDate.Should().BeNull();
        course.CompletionDate.Should().BeNull();
    }

    [Test]
    public void When_The_Course_Is_Ongoing_Then_It_Is_Withdrawn_On_The_Apprenticeship_Withdrawal_Date()
    {
        var course = BuildCourse("ENG", new DateTime(2026, 10, 1), new DateTime(2027, 5, 15));
        var englishAndMaths = new List<MathsAndEnglish> { course };

        englishAndMaths.ApplyApprenticeshipWithdrawal([BuildOnProgramme(ApprenticeshipWithdrawalDate)]);

        course.WithdrawalDate.Should().Be(ApprenticeshipWithdrawalDate);
        course.CompletionDate.Should().BeNull();
    }

    [TestCase("2027-01-20", Description = "Completed before the apprenticeship withdrawal")]
    [TestCase("2027-02-10", Description = "Completed on the apprenticeship withdrawal date")]
    public void When_The_Course_Completed_On_Or_Before_The_Apprenticeship_Withdrawal_Then_It_Is_Unchanged(DateTime completionDate)
    {
        var course = BuildCourse("ENG", new DateTime(2026, 10, 1), new DateTime(2027, 5, 15), completionDate: completionDate);
        var englishAndMaths = new List<MathsAndEnglish> { course };

        englishAndMaths.ApplyApprenticeshipWithdrawal([BuildOnProgramme(ApprenticeshipWithdrawalDate)]);

        course.WithdrawalDate.Should().BeNull();
        course.CompletionDate.Should().Be(completionDate);
    }

    [Test]
    public void When_The_Course_Completed_After_The_Apprenticeship_Withdrawal_Then_It_Is_Withdrawn_And_The_Completion_Is_Cleared()
    {
        var course = BuildCourse("ENG", new DateTime(2026, 10, 1), new DateTime(2027, 5, 15), completionDate: new DateTime(2027, 5, 15));
        var englishAndMaths = new List<MathsAndEnglish> { course };

        englishAndMaths.ApplyApprenticeshipWithdrawal([BuildOnProgramme(ApprenticeshipWithdrawalDate)]);

        course.WithdrawalDate.Should().Be(ApprenticeshipWithdrawalDate);
        course.CompletionDate.Should().BeNull();
    }

    [TestCase("2027-01-15", Description = "Withdrawn before the apprenticeship withdrawal")]
    [TestCase("2027-02-10", Description = "Withdrawn on the apprenticeship withdrawal date")]
    public void When_The_Course_Was_Withdrawn_On_Or_Before_The_Apprenticeship_Withdrawal_Then_It_Is_Unchanged(DateTime withdrawalDate)
    {
        var course = BuildCourse("ENG", new DateTime(2026, 10, 1), new DateTime(2027, 5, 15), withdrawalDate: withdrawalDate);
        var englishAndMaths = new List<MathsAndEnglish> { course };

        englishAndMaths.ApplyApprenticeshipWithdrawal([BuildOnProgramme(ApprenticeshipWithdrawalDate)]);

        course.WithdrawalDate.Should().Be(withdrawalDate);
    }

    [Test]
    public void When_The_Course_Was_Withdrawn_After_The_Apprenticeship_Withdrawal_Then_It_Is_Withdrawn_On_The_Apprenticeship_Withdrawal_Date()
    {
        var course = BuildCourse("ENG", new DateTime(2026, 10, 1), new DateTime(2027, 5, 15), withdrawalDate: new DateTime(2027, 3, 20));
        var englishAndMaths = new List<MathsAndEnglish> { course };

        englishAndMaths.ApplyApprenticeshipWithdrawal([BuildOnProgramme(ApprenticeshipWithdrawalDate)]);

        course.WithdrawalDate.Should().Be(ApprenticeshipWithdrawalDate);
    }

    [Test]
    public void When_The_Course_Has_A_Break_In_Learning_Then_Only_The_Latest_Aim_Is_Withdrawn()
    {
        var beforeBreak = BuildCourse("ENG", new DateTime(2026, 10, 1), new DateTime(2027, 5, 15), pauseDate: new DateTime(2026, 11, 30));
        var afterBreak = BuildCourse("ENG", new DateTime(2027, 1, 4), new DateTime(2027, 6, 18));
        var englishAndMaths = new List<MathsAndEnglish> { afterBreak, beforeBreak };

        englishAndMaths.ApplyApprenticeshipWithdrawal([BuildOnProgramme(ApprenticeshipWithdrawalDate)]);

        beforeBreak.WithdrawalDate.Should().BeNull();
        beforeBreak.PauseDate.Should().Be(new DateTime(2026, 11, 30));
        afterBreak.WithdrawalDate.Should().Be(ApprenticeshipWithdrawalDate);
    }

    [Test]
    public void When_There_Are_Several_Courses_Then_Each_Is_Considered_On_Its_Own_Dates()
    {
        var english = BuildCourse("ENG", new DateTime(2026, 10, 1), new DateTime(2027, 5, 15));
        var maths = BuildCourse("MATHS", new DateTime(2026, 10, 1), new DateTime(2027, 1, 31), completionDate: new DateTime(2027, 1, 20));
        var englishAndMaths = new List<MathsAndEnglish> { english, maths };

        englishAndMaths.ApplyApprenticeshipWithdrawal([BuildOnProgramme(ApprenticeshipWithdrawalDate)]);

        english.WithdrawalDate.Should().Be(ApprenticeshipWithdrawalDate);
        maths.WithdrawalDate.Should().BeNull();
        maths.CompletionDate.Should().Be(new DateTime(2027, 1, 20));
    }

    [Test]
    public void When_The_Apprenticeship_Has_A_Break_In_Learning_Then_The_Withdrawal_Date_Of_The_Latest_Aim_Is_Used()
    {
        var course = BuildCourse("ENG", new DateTime(2026, 10, 1), new DateTime(2027, 5, 15));
        var englishAndMaths = new List<MathsAndEnglish> { course };
        var beforeBreak = BuildOnProgramme(withdrawalDate: null, pauseDate: new DateTime(2026, 11, 30));
        var afterBreak = BuildOnProgramme(ApprenticeshipWithdrawalDate, startDate: new DateTime(2027, 1, 4));

        englishAndMaths.ApplyApprenticeshipWithdrawal([afterBreak, beforeBreak]);

        course.WithdrawalDate.Should().Be(ApprenticeshipWithdrawalDate);
    }

    [Test]
    public void When_There_Are_No_EnglishAndMaths_Courses_Then_Nothing_Happens()
    {
        List<MathsAndEnglish>? englishAndMaths = null;

        var act = () => englishAndMaths.ApplyApprenticeshipWithdrawal([BuildOnProgramme(ApprenticeshipWithdrawalDate)]);

        act.Should().NotThrow();
    }

    private static MathsAndEnglish BuildCourse(string learnAimRef, DateTime startDate, DateTime endDate,
        DateTime? completionDate = null, DateTime? withdrawalDate = null, DateTime? pauseDate = null)
    {
        return new MathsAndEnglish
        {
            LearnAimRef = learnAimRef,
            StartDate = startDate,
            EndDate = endDate,
            CompletionDate = completionDate,
            WithdrawalDate = withdrawalDate,
            PauseDate = pauseDate,
            LearningSupport = []
        };
    }

    private static OnProgrammeRequestDetails BuildOnProgramme(DateTime? withdrawalDate, DateTime? startDate = null, DateTime? pauseDate = null)
    {
        return new OnProgrammeRequestDetails
        {
            StandardCode = 91,
            AgreementId = "AGREEMENT",
            StartDate = startDate ?? ApprenticeshipStartDate,
            ExpectedEndDate = new DateTime(2027, 7, 31),
            WithdrawalDate = withdrawalDate,
            PauseDate = pauseDate
        };
    }
}
