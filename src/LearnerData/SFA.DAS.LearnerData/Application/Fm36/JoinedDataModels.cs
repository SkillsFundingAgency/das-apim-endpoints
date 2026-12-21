using SFA.DAS.LearnerData.Application.Fm36.Common;
using SFA.DAS.LearnerData.Extensions;
using SFA.DAS.LearnerData.Requests;
using SFA.DAS.LearnerData.Responses.EarningsInner;
using SFA.DAS.LearnerData.Responses.LearningInner;
using System.Diagnostics;
using static SFA.DAS.LearnerData.Application.Fm36.Common.EarningsFM36Constants;
using EarningsApprenticeship = SFA.DAS.LearnerData.Responses.EarningsInner.Apprenticeship;
using EarningsEpisode = SFA.DAS.LearnerData.Responses.EarningsInner.Episode;
using Episode = SFA.DAS.LearnerData.Responses.LearningInner.Episode;

namespace SFA.DAS.LearnerData.Application.Fm36;

using Learning = SFA.DAS.LearnerData.Responses.LearningInner.Learning;

// The Models in this file are used to join data from the Learning and Earnings APIs, as well as cached SLD data

/// <summary>
/// This object is the combination of data from the Learning Api, Earnings API and SLD cache for a single learner
/// </summary>
public class JoinedLearnerData
{
    /// <summary> Derived from Apprenticeships API, apprenticeship.Key </summary>
    public Guid Key { get; set; }
    /// <summary> Derived from Apprenticeships API, apprenticeship.Uln </summary>
    public string Uln { get; set; }
    /// <summary> Derived from Apprenticeships API, apprenticeship.StartDate </summary>
    public DateTime StartDate { get; set; }
    /// <summary> Derived from Apprenticeships API, apprenticeship.PlannedEndDate </summary>
    public DateTime PlannedEndDate { get; set; }
    /// <summary> Derived from combining earnings.Episodes and apprenticeship.Episodes</summary>
    public List<JoinedPriceEpisode> Episodes { get; set; }
    /// <summary>Derived from combining sld data with earnings.PeriodsInLearning</summary>
    public List<JoinedLearningDelivery> LearningDeliveries { get; set; } = new List<JoinedLearningDelivery>();
    /// <summary> Learning deliveries grouped by LearnAimRef. </summary>
    public Dictionary<string, List<JoinedLearningDelivery>> ProgramAims { get; set; } = new Dictionary<string, List<JoinedLearningDelivery>>();
    /// <summary> Derived from Apprenticeships API, apprenticeship.AgeAtStartOfApprenticeship </summary>
    public int AgeAtStartOfApprenticeship { get; set; }
    /// <summary> Derived from Apprenticeships API, apprenticeship.WithdrawnDate </summary>
    public DateTime? WithdrawnDate { get; set; }
    /// <summary> Derived from earnings.FundingLineType </summary>
    public string FundingLineType { get; set; }
    /// <summary> Derived from Apprenticeships API, apprenticeship.CompletionDate </summary>
    public DateTime? CompletionDate { get; set; }
    /// <summary> Derived from SLD cache, learner.LearnerRef </summary>
    public string LearnerRef { get; set; }

    /// <summary>
    /// True when the last day of learning is the same as the learning start date (i.e. the learner was withdrawn from the start).
    /// No price episode is reported for these learners.
    /// </summary>
    public bool IsWithdrawnBackToStart =>
        Episodes.Count > 0
        && Episodes.All(x => x.ActualEndDate.HasValue)
        && Episodes.Max(x => x.ActualEndDate!.Value).Date == StartDate.Date;

    internal JoinedLearnerData(Learning learning, EarningsApprenticeship earningsApprenticeship, UpdateLearnerRequest sldLearnerData)
    {
        Key = learning.Key;
        Uln = learning.Uln;
        LearnerRef = sldLearnerData.Learner.LearnerRef;
        StartDate = learning.StartDate;
        PlannedEndDate = learning.PlannedEndDate;

        // The SLD cache holds every on programme aim, but only those for the first apprenticeship are sent to Learning (and so earned on), the rest are ignored
        var firstApprenticeshipOnProgrammes = sldLearnerData.Delivery.OnProgramme.GetFirstApprenticeshipOnProgrammes();

        Episodes = JoinEpisodes(learning, earningsApprenticeship, firstApprenticeshipOnProgrammes);
        LearningDeliveries = JoinLearningDeliveries(sldLearnerData, firstApprenticeshipOnProgrammes, Episodes, earningsApprenticeship);
        AgeAtStartOfApprenticeship = learning.AgeAtStartOfApprenticeship;
        WithdrawnDate = learning.WithdrawnDate;
        FundingLineType = earningsApprenticeship.FundingLineType;
        CompletionDate = learning.CompletionDate;
        ProgramAims = LearningDeliveries
            .GroupBy(ld => ld.LearnAimRef)
            .ToDictionary(g => g.Key, g => g.ToList()); 
    }

    private static List<JoinedPriceEpisode> JoinEpisodes(Learning learning, EarningsApprenticeship earningsApprenticeship, List<OnProgrammeRequestDetails> firstApprenticeshipOnProgrammes)
    {
        var joinedEpisodes = new List<JoinedPriceEpisode>();

        foreach (var apprenticeshipEpisode in learning.Episodes)
        {
            foreach (var apprenticeshipEpisodePrice in apprenticeshipEpisode.Prices)
            {
                var earningEpisode = earningsApprenticeship.Episodes.SingleOrDefault(x => x.Instalments.Any(y => y.EpisodePriceKey == apprenticeshipEpisodePrice.Key));

                var aimSequenceNumber = GetPriceEpisodeAimSequenceNumber(apprenticeshipEpisode, apprenticeshipEpisodePrice, firstApprenticeshipOnProgrammes);

                var joinedEpisode = new JoinedPriceEpisode(apprenticeshipEpisode, apprenticeshipEpisodePrice, earningEpisode, aimSequenceNumber);

                joinedEpisodes.Add(joinedEpisode);
            }

        }

        return joinedEpisodes.OrderBy(x => x.StartDate).ToList();
    }

    /// <summary>
    /// A price episode belongs to the latest starting on programme delivery for the same standard that started on or before the price start date.
    /// If no such delivery exists (e.g. the price starts before the delivery) the earliest delivery for the standard is used.
    /// </summary>
    private static int GetPriceEpisodeAimSequenceNumber(Episode apprenticeshipEpisode, EpisodePrice apprenticeshipEpisodePrice, List<OnProgrammeRequestDetails> allOnProgrammes)
    {
        var onProgrammesForStandard = allOnProgrammes
            .Where(x => x.StandardCode.ToString() == apprenticeshipEpisode.TrainingCode.Trim())
            .ToList();

        var owner = onProgrammesForStandard
            .Where(x => x.StartDate <= apprenticeshipEpisodePrice.StartDate)
            .OrderByDescending(x => x.StartDate)
            .FirstOrDefault()
            ?? onProgrammesForStandard
                .OrderBy(x => x.StartDate)
                .FirstOrDefault();

        return owner?.AimSequenceNumber ?? AimSeqNumber;
    }

    private static List<JoinedLearningDelivery> JoinLearningDeliveries(UpdateLearnerRequest sldLearnerData, List<OnProgrammeRequestDetails> firstApprenticeshipOnProgrammes, List<JoinedPriceEpisode> joinedPriceEpisodes, EarningsApprenticeship earningsApprenticeship)
    {
        var joinedLearningDeliveries = new List<JoinedLearningDelivery>();

        var unassignedAdditionalPayments = joinedPriceEpisodes.SelectMany(x => x.AdditionalPayments).ToList(); // these will be allocated to onprogramme or english and maths deliveries, being removed from this list as they are allocated 

        var allInstalments = joinedPriceEpisodes.SelectMany(x => x.Instalments).ToList();

        foreach (var onProgram in firstApprenticeshipOnProgrammes)
        {
            var delivery = new JoinedOnProgrammeLearningDelivery(onProgram, allInstalments, unassignedAdditionalPayments);

            // Completion instalments are due in the period of the achievement date, which is independent of the delivery's own end date
            delivery.Instalments.AddRange(allInstalments.Where(x =>
                x.InstalmentType == InstalmentType.Completion &&
                OwnsCompletionInstalment(onProgram, firstApprenticeshipOnProgrammes, x)));

            joinedLearningDeliveries.Add(delivery);
        }

        unassignedAdditionalPayments.AddRange(joinedPriceEpisodes.SelectMany(x => x.OutOfRangeAdditionalPayments));// These are additional payments that fell outside of onprogramme range

        foreach (var englishAndMath in sldLearnerData.Delivery.EnglishAndMaths.OrderBy(x=>x.AimSequenceNumber))
        {
            var matchingCourse = earningsApprenticeship.Episodes
                .SelectMany(x => x.EnglishAndMaths)
                .FirstOrDefault(x => x.LearnAimRef == englishAndMath.LearnAimRef);

            var delivery = new JoinedEnglishAndMathsLearningDelivery(
                englishAndMath,
                matchingCourse.Instalments.Select(x => new JoinedInstalment
                {
                    AcademicYear = x.AcademicYear,
                    DeliveryPeriod = x.DeliveryPeriod,
                    Amount = x.Amount,
                    InstalmentType = Enum.Parse<InstalmentType>(x.InstalmentType)
                }),
                unassignedAdditionalPayments);
            joinedLearningDeliveries.Add(delivery);
        }

        return joinedLearningDeliveries;
    }

    /// <summary>
    /// A completion instalment belongs to the latest starting on programme delivery that started on or before the end of the instalment's period
    /// </summary>
    private static bool OwnsCompletionInstalment(OnProgrammeRequestDetails onProgramme, List<OnProgrammeRequestDetails> allOnProgrammes, JoinedInstalment completionInstalment)
    {
        var instalmentPeriodEnd = completionInstalment.AcademicYear.GetDateTime(completionInstalment.DeliveryPeriod).EndOfMonth();

        var owner = allOnProgrammes
            .Where(x => x.StartDate <= instalmentPeriodEnd)
            .OrderByDescending(x => x.StartDate)
            .FirstOrDefault();

        return ReferenceEquals(owner, onProgramme);
    }
}

public class JoinedPriceEpisode
{
    /// <summary> Derived from Apprenticeships API, apprenticeship.Episode.EpisodePrice.TrainingCode </summary>
    public string TrainingCode { get; set; }

    /// <summary> Derived from Apprenticeships API, apprenticeship.Episode.EpisodePrice.StartDate </summary>
    public DateTime StartDate { get; set; }

    /// <summary> Derived from Apprenticeships API, apprenticeship.Episode.EpisodePrice.EndDate </summary>
    public DateTime EndDate { get; set; }

    /// <summary> Derived from combining earnings.Instalments and apprenticeship.Episode.EpisodePrice</summary>
    public List<JoinedInstalment> Instalments { get; set; }

    /// <summary> Derived from combining earnings.AdditionalPayments and apprenticeship.Episode.EpisodePrice</summary>
    public List<JoinedAdditionalPayment> AdditionalPayments { get; set; }

    /// <summary> 
    /// These are additional payments that belong to the episode, but are outside of the onprogramme start and end date. 
    /// These may belong to english or maths aims
    /// Derived from combining earnings.AdditionalPayments and apprenticeship.Episode.EpisodePrice 
    /// </summary>
    public List<JoinedAdditionalPayment> OutOfRangeAdditionalPayments { get; set; }

    /// <summary> Derived from earnings.CompletionPayment </summary>
    public decimal CompletionPayment { get; set; }

    /// <summary> Derived from earnings.OnProgramTotal </summary>
    public decimal OnProgramTotal { get; set; }

    /// <summary> Derived from apprenticeship.Episode.EpisodePrice.TotalPrice </summary>
    public decimal TotalPrice { get; set; }

    /// <summary> Derived from apprenticeship.Episode.EpisodePrice.TrainingPrice </summary>
    public decimal? TrainingPrice { get; set; }

    /// <summary> Derived from apprenticeship.Episode.EpisodePrice.EndPointAssessmentPrice </summary>
    public decimal? EndPointAssessmentPrice { get; set; }

    /// <summary> Derived from earnings.Episode.FundingBandMaximum </summary>
    public decimal FundingBandMaximum { get; set; }

    /// <summary>
    /// Denotes an episode terminated by an "artificial" academic year-end boundary
    /// </summary>
    public bool IsTerminatedByAcademicYearEnd { get; set; }
    public Guid EpisodePriceKey { get; set; }

    /// <summary> Derived from Apprenticeships API, apprenticeship.Episodes.LastDayOfLearning </summary>
    public DateTime? ActualEndDate { get; set; }

    /// <summary> Derived from SLD cache, the AimSequenceNumber of the onProgramme delivery the price belongs to </summary>
    public int AimSequenceNumber { get; set; }

    public JoinedPriceEpisode()
    {

    }

    /// <summary>
    /// Constructs a new JoinedPriceEpisode by joining data from an ApprenticeshipEpisode, ApprenticeshipEpisodePrice and EarningsEpisode
    /// </summary>
    /// <param name="apprenticeshipEpisode"></param>
    /// <param name="apprenticeshipEpisodePrice"></param>
    /// <param name="earningsEpisode"></param>
    /// <param name="aimSequenceNumber"></param>
    public JoinedPriceEpisode(Episode apprenticeshipEpisode, EpisodePrice apprenticeshipEpisodePrice, EarningsEpisode? earningsEpisode, int aimSequenceNumber)
    {
        EpisodePriceKey = apprenticeshipEpisodePrice.Key;
        AimSequenceNumber = aimSequenceNumber;
        TrainingCode = apprenticeshipEpisode.TrainingCode;
        StartDate = apprenticeshipEpisodePrice.StartDate;
        EndDate = apprenticeshipEpisodePrice.EndDate;
        CompletionPayment = earningsEpisode?.CompletionPayment ?? 0;
        OnProgramTotal = earningsEpisode?.OnProgramTotal ?? 0;
        TotalPrice = apprenticeshipEpisodePrice.TotalPrice;
        TrainingPrice = apprenticeshipEpisodePrice.TrainingPrice;
        EndPointAssessmentPrice = apprenticeshipEpisodePrice.EndPointAssessmentPrice;
        FundingBandMaximum = earningsEpisode?.FundingBandMaximum ?? 0;
        Instalments = GetInstalments(apprenticeshipEpisodePrice, earningsEpisode?.Instalments ?? []);

        var allAdditionalPayments = GetAdditionalPayments(apprenticeshipEpisodePrice, earningsEpisode?.AdditionalPayments ?? []);

        AdditionalPayments = allAdditionalPayments.Where(x =>
                x.DueDate >= apprenticeshipEpisodePrice.StartDate &&
                x.DueDate <= apprenticeshipEpisodePrice.EndDate).ToList();

        OutOfRangeAdditionalPayments = allAdditionalPayments.Except(AdditionalPayments).ToList();

        ActualEndDate = apprenticeshipEpisode.LastDayOfLearning;
    }

    /// <summary>
    /// This constructor creates a new JoinedPriceEpisode based on an existing JoinedPriceEpisode, but sets the StartDate and EndDate and 
    /// only includes Instalments and AdditionalPayments for that academic year (excluding instalments that "overlap" other academic years)
    /// </summary>
    public JoinedPriceEpisode(JoinedPriceEpisode existingEpisode, DateTime newStartDate, DateTime newEndDate, short academicYear, bool isTerminatedByAcademicYearEnd)
    {
        EpisodePriceKey = existingEpisode.EpisodePriceKey;
        AimSequenceNumber = existingEpisode.AimSequenceNumber;
        StartDate = newStartDate;
        EndDate = newEndDate;
        TrainingCode = existingEpisode.TrainingCode;
        CompletionPayment = existingEpisode.CompletionPayment;
        OnProgramTotal = existingEpisode.OnProgramTotal;
        TotalPrice = existingEpisode.TotalPrice;
        TrainingPrice = existingEpisode.TrainingPrice;
        EndPointAssessmentPrice = existingEpisode.EndPointAssessmentPrice;
        FundingBandMaximum = existingEpisode.FundingBandMaximum;
        Instalments = existingEpisode.Instalments.Where(x => x.AcademicYear == academicYear).ToList();
        AdditionalPayments = existingEpisode.AdditionalPayments.Where(x => x.AcademicYear == academicYear).ToList();
        IsTerminatedByAcademicYearEnd = isTerminatedByAcademicYearEnd;
        ActualEndDate = existingEpisode.ActualEndDate;
    }

    private List<JoinedInstalment> GetInstalments(EpisodePrice apprenticeshipEpisodePrice, List<Instalment> instalments)
    {
        var matchingInstalments = instalments
            .Where(x => x.EpisodePriceKey == apprenticeshipEpisodePrice.Key)
            .Select(x => new JoinedInstalment
            {
                AcademicYear = x.AcademicYear,
                DeliveryPeriod = x.DeliveryPeriod,
                Amount = x.Amount,
                InstalmentType = Enum.Parse<InstalmentType>(x.InstalmentType)
            })
            .OrderBy(x => x.AcademicYear)
            .ThenBy(x => x.DeliveryPeriod)
            .ToList();

        if (matchingInstalments.Any())
        {
            return matchingInstalments;
        }

        return ResolveLegacyInstalments(apprenticeshipEpisodePrice, instalments);
    }

    // This beautiful method can be deleted once all Instalment records in the earnings database have the EpisodePriceKey populated
    private static List<JoinedInstalment> ResolveLegacyInstalments(EpisodePrice apprenticeshipEpisodePrice, List<Instalment> instalments)
    {
        return instalments.Where(y =>
                y.AcademicYear.GetDateTime(y.DeliveryPeriod) >= apprenticeshipEpisodePrice.StartDate &&
                y.AcademicYear.GetDateTime(y.DeliveryPeriod) <= apprenticeshipEpisodePrice.EndDate)
            .Select(x => new JoinedInstalment
            {
                AcademicYear = x.AcademicYear,
                DeliveryPeriod = x.DeliveryPeriod,
                Amount = x.Amount
            }).ToList();
    }

    private List<JoinedAdditionalPayment> GetAdditionalPayments(EpisodePrice apprenticeshipEpisodePrice, List<AdditionalPayment> additionalPayments)
    {
        var allAdditionalPayments = additionalPayments.Select(x => new JoinedAdditionalPayment
        {
            AcademicYear = x.AcademicYear,
            DeliveryPeriod = x.DeliveryPeriod,
            Amount = x.Amount,
            AdditionalPaymentType = x.AdditionalPaymentType,
            DueDate = x.DueDate,
            LearnAimRef = x.LearnAimRef
        }).ToList();

        return allAdditionalPayments;
    }
}

public abstract class JoinedLearningDelivery
{
    public int AimSequenceNumber { get; set; }
    public string LearnAimRef { get; set; }
    public List<JoinedInstalment> Instalments { get; set; }
    public List<JoinedAdditionalPayment> AdditionalPayments { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime ExpectedEndDate { get; set; }
}

public class JoinedOnProgrammeLearningDelivery : JoinedLearningDelivery
{
    public JoinedOnProgrammeLearningDelivery(OnProgrammeRequestDetails onProgramme, IEnumerable<JoinedInstalment> instalments, List<JoinedAdditionalPayment> unassignedAdditionalPayments)
    {
        var startDate = onProgramme.StartDate;
        var endDate = onProgramme.PauseDate ?? onProgramme.CompletionDate ?? onProgramme.ExpectedEndDate;

        AimSequenceNumber = onProgramme.AimSequenceNumber;
        LearnAimRef = onProgramme.LearnAimRef;

        // Completion instalments are not included here, they are allocated by JoinedLearnerData as they are not bound by the delivery's end date
        Instalments = instalments
            .Where(x => x.InstalmentType != InstalmentType.Completion)
            .Where(x =>
            {
                var periodStart = x.AcademicYear.GetDateTime(x.DeliveryPeriod);

                // A balancing instalment sits in the period of the completion date, which usually ends after the completion date itself
                var isWithinEndDate = x.InstalmentType == InstalmentType.Balancing
                    ? periodStart <= endDate
                    : periodStart.EndOfMonth() <= endDate;

                return periodStart.EndOfMonth() >= startDate && isWithinEndDate;
            })
            .ToList();

        // Payments belonging to an English and maths course (LearnAimRef set) are allocated to that course's delivery instead
        AdditionalPayments = unassignedAdditionalPayments.TakeMatching(startDate, endDate, learnAimRef: null,
            includedTypes: [
                AdditionalPaymentsTypes.ProviderIncentive, 
                AdditionalPaymentsTypes.EmployerIncentive, 
                AdditionalPaymentsTypes.LearningSupport
            ]);

        StartDate = onProgramme.StartDate;
        ExpectedEndDate = onProgramme.ExpectedEndDate;
    }
}

public class JoinedEnglishAndMathsLearningDelivery : JoinedLearningDelivery
{
    /// <summary> Derived from the SLD englishAndMaths WithdrawalDate (the Learning and Earnings APIs do not return this per course) </summary>
    public DateTime? WithdrawalDate { get; set; }

    public JoinedEnglishAndMathsLearningDelivery(MathsAndEnglish englishAndMath, IEnumerable<JoinedInstalment> instalments, List<JoinedAdditionalPayment> unassignedAdditionalPayments)
    {
        var startDate = englishAndMath.StartDate;
        var endDate = englishAndMath.PauseDate ?? englishAndMath.CompletionDate ?? englishAndMath.EndDate;

        AimSequenceNumber = englishAndMath.AimSequenceNumber ?? 0;
        LearnAimRef = englishAndMath.LearnAimRef;

        Instalments = instalments
            .Where(x => x.AcademicYear.GetDateTime(x.DeliveryPeriod).EndOfMonth() >= startDate &&
                        x.AcademicYear.GetDateTime(x.DeliveryPeriod).EndOfMonth() <= endDate)
            .ToList();

        AdditionalPayments = unassignedAdditionalPayments.TakeMatching(startDate, endDate, learnAimRef: englishAndMath.LearnAimRef,
            includedTypes: [ AdditionalPaymentsTypes.LearningSupport ]);

        StartDate = englishAndMath.StartDate;
        ExpectedEndDate = englishAndMath.EndDate;
        WithdrawalDate = englishAndMath.WithdrawalDate;
    }
}

[DebuggerDisplay("AY: {AcademicYear}, DP: {DeliveryPeriod}, Amount: {Amount}, InstalmentType: {InstalmentType}")]
public class JoinedInstalment
{
    public short AcademicYear { get; set; }
    public byte DeliveryPeriod { get; set; }
    public decimal Amount { get; set; }
    public InstalmentType InstalmentType { get; set; }
}

public enum InstalmentType
{
    Regular = 0,
    Completion = 1,
    Balancing = 2
}

public class JoinedAdditionalPayment
{
    public short AcademicYear { get; set; }
    public byte DeliveryPeriod { get; set; }
    public decimal Amount { get; set; }
    public string AdditionalPaymentType { get; set; }
    public DateTime DueDate { get; set; }

    /// <summary> The English and maths course the payment belongs to, or null for payments on the apprenticeship (on-programme) aim </summary>
    public string? LearnAimRef { get; set; }
}