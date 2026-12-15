using AutoFixture;
using SFA.DAS.LearnerData.Application.UpdateLearner;
using SFA.DAS.LearnerData.Enums;
using SFA.DAS.LearnerData.Requests;
using SFA.DAS.LearnerData.Requests.EarningsInner;
using SFA.DAS.LearnerData.Requests.LearningInner;
using SFA.DAS.LearnerData.Responses.LearningInner;
using SFA.DAS.LearnerData.Services;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.InnerApi.Requests.Courses;
using SFA.DAS.SharedOuterApi.Types.InnerApi.Responses.Courses;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.LearnerData.UnitTests.Application.Services;

[TestFixture]
public class UpdateEarningsOnProgrammeRequestBuilderTests
{
    private readonly IFixture _fixture = new Fixture().Customize(new JsonNodeCustomization());
    private Mock<ICourseService> _courseService;
    private UpdateEarningsOnProgrammeRequestBuilder _sut;

    [SetUp]
    public void SetUp()
    {
        _courseService = new Mock<ICourseService>();
        _sut = new UpdateEarningsOnProgrammeRequestBuilder(_courseService.Object);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Build_Should_Map_Payload_Without_FundingBandUpdate(bool completion)
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();
        var putRequest = _fixture.Create<UpdateLearningApiPutRequest>();
        var response = _fixture.Build<UpdateLearnerApiPutResponse>()
                               .With(r => r.Changes, new List<UpdateLearnerApiPutResponse.LearningUpdateChanges>())
                               .Create();

        var agreementId = command.UpdateLearnerRequest.Delivery.OnProgramme.First().AgreementId;

        if (!completion)
        {
            putRequest.Data.Learner.CompletionDate = null;
            command.UpdateLearnerRequest.Delivery.OnProgramme.ForEach(x => x.CompletionDate = null);
        }
            

        // Act
        var result = await _sut.Build(command.Ukprn, command.UpdateLearnerRequest, response, putRequest.Data, false);

        // Assert
        result.PutUrl.Should().Be($"learning/{response.LearningKey}/on-programme");
        result.Data.CompletionDate.Should().Be(putRequest.Data.Learner.CompletionDate);
        result.Data.WithdrawalDate.Should().Be(putRequest.Data.OnProgramme.WithdrawalDate);
        result.Data.PauseDate.Should().Be(putRequest.Data.OnProgramme.PauseDate);
        result.Data.AchievementDate.Should().Be(putRequest.Data.OnProgramme.AchievementDate);
        result.Data.ApprenticeshipEpisodeKey.Should().Be(response.LearningEpisodeKey);
        result.Data.DateOfBirth.Should().Be(putRequest.Data.Learner.DateOfBirth);

        result.Data.Prices.Should().BeEquivalentTo(response.Prices.Select(x => new PriceItem
        {
            Key = x.Key,
            StartDate = x.StartDate,
            EndDate = x.EndDate,
            TrainingPrice = x.TrainingPrice,
            EndPointAssessmentPrice = x.EndPointAssessmentPrice,
            TotalPrice = x.TotalPrice
        }));

        result.Data.PeriodsInLearning.Should().BeEquivalentTo(
            command.UpdateLearnerRequest.Delivery.OnProgramme
                .Where(x => x.AgreementId == agreementId)
                .Select(x => new PeriodInLearningItem
                {
                    StartDate = x.StartDate,
                    EndDate = x.PauseDate ?? x.WithdrawalDate ?? x.CompletionDate,
                    OriginalExpectedEndDate = x.ExpectedEndDate
                }));


        result.Data.FundingBandMaximum.Should().BeNull();
        result.Data.IncludesFundingBandMaximumUpdate.Should().BeFalse();
    }

    [Test]
    public async Task Build_Should_Set_FundingBandMaximum_When_Prices_Change()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();
        var putRequest = _fixture.Create<UpdateLearningApiPutRequest>();
        var response = _fixture.Build<UpdateLearnerApiPutResponse>()
                               .With(r => r.Changes, [UpdateLearnerApiPutResponse.LearningUpdateChanges.Prices])
                               .Create();

        var expectedFundingBand = 9000;
        _courseService.Setup(c => c.GetStandardDetailsById(It.IsAny<string>()))
                         .ReturnsAsync(new StandardDetailResponse
                         {
                             ApprenticeshipFunding =
                             [
                                 new ApprenticeshipFunding
                                 {
                                     EffectiveFrom = DateTime.UtcNow.AddMonths(-1),
                                     EffectiveTo = DateTime.UtcNow.AddMonths(1),
                                     MaxEmployerLevyCap = expectedFundingBand
                                 }
                             ]
                         });

        // Act
        var result = await _sut.Build(command.Ukprn, command.UpdateLearnerRequest, response, putRequest.Data, false);

        // Assert
        result.Data.FundingBandMaximum.Should().Be(expectedFundingBand);
        result.Data.IncludesFundingBandMaximumUpdate.Should().BeTrue();
    }
    
    [Test]
    public async Task Build_Should_Set_CareDetails()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();
        var putRequest = _fixture.Create<UpdateLearningApiPutRequest>();
        var response = _fixture.Build<UpdateLearnerApiPutResponse>()
                               .With(r => r.Changes, new List<UpdateLearnerApiPutResponse.LearningUpdateChanges>())
                               .Create();

        // Act
        var result = await _sut.Build(command.Ukprn, command.UpdateLearnerRequest, response, putRequest.Data, false);

        // Assert
        result.PutUrl.Should().Be($"learning/{response.LearningKey}/on-programme");
        result.Data.Care.HasEHCP.Should().Be(putRequest.Data.Learner.Care.HasEHCP);
        result.Data.Care.IsCareLeaver.Should().Be(putRequest.Data.Learner.Care.IsCareLeaver);
        result.Data.Care.CareLeaverEmployerConsentGiven.Should().Be(putRequest.Data.Learner.Care.CareLeaverEmployerConsentGiven);

    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Build_Should_Set_FurtherApprovalRequired(bool furtherApprovalRequired)
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();
        var putRequest = _fixture.Create<UpdateLearningApiPutRequest>();
        var response = _fixture.Build<UpdateLearnerApiPutResponse>()
                               .With(r => r.Changes, new List<UpdateLearnerApiPutResponse.LearningUpdateChanges>())
                               .Create();

        // Act
        var result = await _sut.Build(command.Ukprn, command.UpdateLearnerRequest, response, putRequest.Data, furtherApprovalRequired);

        // Assert
        result.Data.FurtherApprovalRequired.Should().Be(furtherApprovalRequired);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Build_For_A_Created_Learner_Passes_Further_Approval(bool furtherApprovalRequired)
    {
        // Arrange: a reinstating POST can need further approval, just as a PUT can
        var createLearnerRequest = _fixture.Create<CreateLearnerRequest>();
        var putRequest = _fixture.Create<UpdateLearningApiPutRequest>();
        var response = _fixture.Build<UpdateLearnerApiPutResponse>()
                               .With(r => r.Changes, new List<UpdateLearnerApiPutResponse.LearningUpdateChanges>())
                               .Create();

        // Act
        var result = await _sut.Build(_fixture.Create<Guid>(), createLearnerRequest, response, putRequest.Data, furtherApprovalRequired);

        // Assert
        result.Data.FurtherApprovalRequired.Should().Be(furtherApprovalRequired);
    }

    [Test]
    public async Task Build_For_An_Approved_Learning_Sets_The_Approved_Learning_Details()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();
        var putRequest = _fixture.Create<UpdateLearningApiPutRequest>();
        var response = _fixture.Build<UpdateLearnerApiPutResponse>()
                               .With(r => r.Changes, new List<UpdateLearnerApiPutResponse.LearningUpdateChanges>())
                               .With(r => r.IsApproved, true)
                               .With(r => r.EmployerAccountId, 1001)
                               .With(r => r.FundingAccountId, 2002)
                               .With(r => r.EmployerType, EmployerType.NonLevy)
                               .Create();

        // Act
        var result = await _sut.Build(10005077, command.UpdateLearnerRequest, response, putRequest.Data, false);

        // Assert
        var details = result.Data.ApprovedLearningDetails;
        details.Should().NotBeNull();
        details!.ApprovalsApprenticeshipId.Should().Be(response.ApprovalsApprenticeshipId);
        details.Uln.Should().Be(command.UpdateLearnerRequest.Learner.Uln.ToString());
        details.Ukprn.Should().Be(10005077);
        details.TrainingCode.Should().Be(putRequest.Data.OnProgramme.TrainingCode);
        details.EmployerAccountId.Should().Be(1001);
        details.FundingAccountId.Should().Be(2002);
        details.EmployerType.Should().Be(EmployerType.NonLevy);
    }

    [Test]
    public async Task Build_For_An_Unapproved_Learning_Sets_No_Approved_Learning_Details()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();
        var putRequest = _fixture.Create<UpdateLearningApiPutRequest>();
        var response = _fixture.Build<UpdateLearnerApiPutResponse>()
                               .With(r => r.Changes, new List<UpdateLearnerApiPutResponse.LearningUpdateChanges>())
                               .With(r => r.IsApproved, false)
                               .Create();

        // Act
        var result = await _sut.Build(command.Ukprn, command.UpdateLearnerRequest, response, putRequest.Data, false);

        // Assert
        result.Data.ApprovedLearningDetails.Should().BeNull();
    }

    [Test]
    public async Task Build_Sets_No_Approved_Learning_Details_When_Learning_Returns_No_Employer_Account()
    {
        // Arrange: a Learning API that does not yet return the employer details
        var command = _fixture.Create<UpdateLearnerCommand>();
        var putRequest = _fixture.Create<UpdateLearningApiPutRequest>();
        var response = _fixture.Build<UpdateLearnerApiPutResponse>()
                               .With(r => r.Changes, new List<UpdateLearnerApiPutResponse.LearningUpdateChanges>())
                               .With(r => r.IsApproved, true)
                               .Without(r => r.EmployerAccountId)
                               .Without(r => r.FundingAccountId)
                               .Create();

        // Act
        var result = await _sut.Build(command.Ukprn, command.UpdateLearnerRequest, response, putRequest.Data, false);

        // Assert
        result.Data.ApprovedLearningDetails.Should().BeNull();
    }

    [Test]
    public async Task Build_For_A_Created_Learner_Sets_No_Approved_Learning_Details()
    {
        // Arrange
        var createLearnerRequest = _fixture.Create<CreateLearnerRequest>();
        var putRequest = _fixture.Create<UpdateLearningApiPutRequest>();
        var response = _fixture.Build<UpdateLearnerApiPutResponse>()
                               .With(r => r.Changes, new List<UpdateLearnerApiPutResponse.LearningUpdateChanges>())
                               .With(r => r.IsApproved, true)
                               .With(r => r.EmployerAccountId, 1001)
                               .With(r => r.FundingAccountId, 2002)
                               .Create();

        // Act
        var result = await _sut.Build(_fixture.Create<Guid>(), createLearnerRequest, response, putRequest.Data, false);

        // Assert
        result.Data.ApprovedLearningDetails.Should().BeNull();
    }
}
