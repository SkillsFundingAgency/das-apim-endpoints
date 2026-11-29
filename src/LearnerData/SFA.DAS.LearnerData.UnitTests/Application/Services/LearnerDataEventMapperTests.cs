using AutoFixture;
using SFA.DAS.Common.Domain.Types;
using SFA.DAS.LearnerData.Requests;
using SFA.DAS.LearnerData.Services;

namespace SFA.DAS.LearnerData.UnitTests.Application.Services
{
    [TestFixture]
    public class LearnerDataEventMapperTests
    {
        private readonly Fixture _fixture = new();
        private readonly LearnerDataEventMapper _sut = new();

        [Test]
        public void Then_maps_all_fields_onto_the_event()
        {
            // Arrange
            var ukprn = _fixture.Create<long>();
            var learner = _fixture.Create<LearnerRequestDetails>();
            var onProgramme = _fixture.Create<OnProgrammeRequestDetails>();
            var learningType = LearningType.Apprenticeship;
            var correlationId = _fixture.Create<Guid>();
            var receivedDate = _fixture.Create<DateTime>();
            var consumerReference = _fixture.Create<string>();
            var learningKey = _fixture.Create<Guid>();
            var expectedCost = onProgramme.Costs!.OrderBy(c => c.FromDate).First();

            // Act
            var result = _sut.Build(ukprn, learner, onProgramme, onProgramme, learningType, correlationId, receivedDate, consumerReference, learningKey, true);

            // Assert
            result.Should().BeEquivalentTo(new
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
                EpaoPrice = expectedCost.EpaoPrice,
                TrainingPrice = expectedCost.TrainingPrice,
                AgreementId = onProgramme.AgreementId,
                IsFlexiJob = onProgramme.IsFlexiJob!.Value,
                StandardCode = onProgramme.StandardCode,
                CorrelationId = correlationId,
                ReceivedDate = receivedDate,
                ConsumerReference = consumerReference,
                LearningType = learningType,
                LearningKey = learningKey,
                OnServicePayments = true,
                WithdrawalDate = onProgramme.WithdrawalDate,
                CompletionDate = onProgramme.CompletionDate
            });
        }

        [Test]
        public void Then_defaults_prices_when_no_costs_are_supplied()
        {
            // Arrange
            var onProgramme = _fixture.Build<OnProgrammeRequestDetails>()
                .With(x => x.Costs, (List<CostDetails>?)null)
                .Create();
            var learner = _fixture.Create<LearnerRequestDetails>();

            // Act
            var result = _sut.Build(1, learner, onProgramme, onProgramme, LearningType.Apprenticeship, Guid.NewGuid(), DateTime.Today, null, null, false);

            // Assert
            result.TrainingPrice.Should().Be(0);
            result.EpaoPrice.Should().Be(0);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Then_maps_whether_the_learner_is_paid_through_our_calc(bool onServicePayments)
        {
            // Arrange
            var onProgramme = _fixture.Create<OnProgrammeRequestDetails>();
            var learner = _fixture.Create<LearnerRequestDetails>();

            // Act
            var result = _sut.Build(1, learner, onProgramme, onProgramme, LearningType.Apprenticeship, Guid.NewGuid(), DateTime.Today, null, null, onServicePayments);

            // Assert
            result.OnServicePayments.Should().Be(onServicePayments);
            result.LearningKey.Should().BeNull();
        }

        [Test]
        public void Then_the_withdrawal_date_is_taken_from_the_latest_on_programme_when_paid_through_our_calc()
        {
            // Arrange
            var earliestOnProgramme = _fixture.Build<OnProgrammeRequestDetails>()
                .With(x => x.WithdrawalDate, (DateTime?)null)
                .With(x => x.CompletionDate, (DateTime?)null)
                .Create();
            var latestOnProgramme = _fixture.Build<OnProgrammeRequestDetails>()
                .With(x => x.WithdrawalDate, new DateTime(2026, 3, 1))
                .With(x => x.CompletionDate, (DateTime?)null)
                .Create();
            var learner = _fixture.Create<LearnerRequestDetails>();

            // Act
            var result = _sut.Build(1, learner, earliestOnProgramme, latestOnProgramme, LearningType.Apprenticeship, Guid.NewGuid(), DateTime.Today, null, Guid.NewGuid(), true);

            // Assert
            result.WithdrawalDate.Should().Be(new DateTime(2026, 3, 1));
            result.CompletionDate.Should().BeNull();
            result.StartDate.Should().Be(earliestOnProgramme.StartDate);
        }

        [Test]
        public void Then_the_completion_date_is_taken_from_the_latest_on_programme_when_paid_through_our_calc()
        {
            // Arrange
            var earliestOnProgramme = _fixture.Build<OnProgrammeRequestDetails>()
                .With(x => x.WithdrawalDate, (DateTime?)null)
                .With(x => x.CompletionDate, (DateTime?)null)
                .Create();
            var latestOnProgramme = _fixture.Build<OnProgrammeRequestDetails>()
                .With(x => x.WithdrawalDate, (DateTime?)null)
                .With(x => x.CompletionDate, new DateTime(2026, 7, 31))
                .Create();
            var learner = _fixture.Create<LearnerRequestDetails>();

            // Act
            var result = _sut.Build(1, learner, earliestOnProgramme, latestOnProgramme, LearningType.Apprenticeship, Guid.NewGuid(), DateTime.Today, null, Guid.NewGuid(), true);

            // Assert
            result.CompletionDate.Should().Be(new DateTime(2026, 7, 31));
            result.WithdrawalDate.Should().BeNull();
        }

        [Test]
        public void Then_withdrawal_and_completion_are_not_sent_when_not_paid_through_our_calc()
        {
            // Arrange
            var onProgramme = _fixture.Build<OnProgrammeRequestDetails>()
                .With(x => x.WithdrawalDate, new DateTime(2026, 3, 1))
                .With(x => x.CompletionDate, new DateTime(2026, 7, 31))
                .Create();
            var learner = _fixture.Create<LearnerRequestDetails>();

            // Act
            var result = _sut.Build(1, learner, onProgramme, onProgramme, LearningType.Apprenticeship, Guid.NewGuid(), DateTime.Today, null, Guid.NewGuid(), false);

            // Assert
            result.OnServicePayments.Should().BeFalse();
            result.WithdrawalDate.Should().BeNull();
            result.CompletionDate.Should().BeNull();
        }
    }
}
