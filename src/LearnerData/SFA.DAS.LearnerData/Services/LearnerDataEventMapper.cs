using SFA.DAS.Common.Domain.Types;
using SFA.DAS.LearnerData.Events;
using SFA.DAS.LearnerData.Extensions;
using SFA.DAS.LearnerData.Requests;

namespace SFA.DAS.LearnerData.Services;

public interface ILearnerDataEventMapper
{
    LearnerDataEvent Build(
        long ukprn,
        LearnerRequestDetails learner,
        OnProgrammeRequestDetails onProgramme,
        OnProgrammeRequestDetails latestOnProgramme,
        LearningType learningType,
        Guid correlationId,
        DateTime receivedDate,
        string? consumerReference,
        Guid? learningKey,
        bool onServicePayments);
}

public class LearnerDataEventMapper : ILearnerDataEventMapper
{
    /// <param name="onProgramme">The earliest on-programme item of the apprenticeship, which the event is built from.</param>
    /// <param name="latestOnProgramme">The latest on-programme item of the same apprenticeship (differs from
    /// <paramref name="onProgramme"/> after a break in learning), which holds any withdrawal or completion.</param>
    public LearnerDataEvent Build(
        long ukprn,
        LearnerRequestDetails learner,
        OnProgrammeRequestDetails onProgramme,
        OnProgrammeRequestDetails latestOnProgramme,
        LearningType learningType,
        Guid correlationId,
        DateTime receivedDate,
        string? consumerReference,
        Guid? learningKey,
        bool onServicePayments)
    {
        var cost = onProgramme.Costs.GetCostsOrDefault(onProgramme.StartDate).OrderBy(c => c.FromDate).First();

        return new LearnerDataEvent
        {
            ULN = learner.Uln,
            UKPRN = ukprn,
            FirstName = learner.FirstName,
            LastName = learner.LastName,
            Email = learner.Email,
            DoB = learner.Dob,
            StartDate = onProgramme.StartDate,
            PlannedEndDate = onProgramme.ExpectedEndDate,
            PercentageLearningToBeDelivered = onProgramme.PercentageOfTrainingLeft,
            EpaoPrice = cost.EpaoPrice ?? 0,
            TrainingPrice = cost.TrainingPrice,
            AgreementId = onProgramme.AgreementId,
            IsFlexiJob = onProgramme.IsFlexiJob!.Value,
            StandardCode = onProgramme.StandardCode,
            CorrelationId = correlationId,
            ReceivedDate = receivedDate,
            ConsumerReference = consumerReference,
            LearningType = learningType,
            LearningKey = learningKey,
            OnServicePayments = onServicePayments,
            // only learners we're paying have their changes sent to Approvals
            WithdrawalDate = onServicePayments ? latestOnProgramme.WithdrawalDate : null,
            CompletionDate = onServicePayments ? latestOnProgramme.CompletionDate : null
        };
    }
}
