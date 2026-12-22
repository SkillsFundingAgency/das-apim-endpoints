using AutoFixture;
using Microsoft.Extensions.Logging;
using SFA.DAS.Common.Domain.Types;
using NServiceBus;
using SFA.DAS.LearnerData.Application.CreateLearner;
using SFA.DAS.LearnerData.Events;
using SFA.DAS.LearnerData.Requests;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.LearnerData.Services;
using SFA.DAS.LearnerData.Services.ShortCourses;
using SFA.DAS.LearnerData.Requests.LearningInner;
using SFA.DAS.LearnerData.Requests.EarningsInner;
using SFA.DAS.LearnerData.Responses.LearningInner;
using SFA.DAS.LearnerData.Application.UpdateLearner;
using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.LearnerData.Configuration;
using SFA.DAS.LearnerData.Enums;
using SFA.DAS.SharedOuterApi.Types.InnerApi.Responses.Courses;
using System.Net;

namespace SFA.DAS.LearnerData.UnitTests.Application.CreateLearner;

public class WhenCreatingLearners
{
    private Fixture _fixture;

#pragma warning disable CS8618 // Non-nullable field, instantiated in SetUp method
    private Mock<IMessageSession> _mockMessageSession;
    private Mock<ILogger<CreateLearnerCommandHandler>> _mockLogger;
    private Mock<ILearningApiClient<LearningApiConfiguration>> _mockLearningApiClient;
    private Mock<IEarningsApiClient<EarningsApiConfiguration>> _mockEarningsApiClient;
    private Mock<ICreateDraftLearningApiPostRequestBuilder> _mockCreateDraftLearningApiPostRequestBuilder;
    private Mock<IUpdateEarningsOnProgrammeRequestBuilder> _mockUpdateEarningsOnProgrammeRequestBuilder;
    private Mock<IUpdateEarningsEnglishAndMathsRequestBuilder> _mockUpdateEarningsEnglishAndMathsRequestBuilder;
    private Mock<ICreateUnapprovedApprenticeshipLearningRequestBuilder> _mockCreateUnapprovedApprenticeshipLearningRequestBuilder;
    private Mock<ICourseService> _mockCourseService;
    private Mock<IFurtherApprovalService> _mockFurtherApprovalService;
    private Mock<ILearnerDataCacheService> _mockLearnerDataCacheService;
    private CreateLearnerCommandHandler _sut;


    public WhenCreatingLearners()
    {
        _fixture = new Fixture();
    }
#pragma warning restore CS8618 // Non-nullable field, instantiated in SetUp method

    [SetUp]
    public void Setup()
    {
        _mockMessageSession = new Mock<IMessageSession>();
        _mockLogger = new Mock<ILogger<CreateLearnerCommandHandler>>();
        _mockLearningApiClient = new Mock<ILearningApiClient<LearningApiConfiguration>>();
        _mockEarningsApiClient = new Mock<IEarningsApiClient<EarningsApiConfiguration>>();
        _mockCreateDraftLearningApiPostRequestBuilder = new Mock<ICreateDraftLearningApiPostRequestBuilder>();
        _mockUpdateEarningsOnProgrammeRequestBuilder = new Mock<IUpdateEarningsOnProgrammeRequestBuilder>();
        _mockUpdateEarningsEnglishAndMathsRequestBuilder = new Mock<IUpdateEarningsEnglishAndMathsRequestBuilder>();
        _mockCreateUnapprovedApprenticeshipLearningRequestBuilder = new Mock<ICreateUnapprovedApprenticeshipLearningRequestBuilder>();
        _mockCourseService = new Mock<ICourseService>();
        _mockFurtherApprovalService = new Mock<IFurtherApprovalService>();
        _mockLearnerDataCacheService = new Mock<ILearnerDataCacheService>();

        _sut =new CreateLearnerCommandHandler(
            _mockLogger.Object,
            _mockMessageSession.Object,
            _mockLearningApiClient.Object,
            _mockCreateDraftLearningApiPostRequestBuilder.Object,
            _mockEarningsApiClient.Object,
            _mockUpdateEarningsOnProgrammeRequestBuilder.Object,
            _mockUpdateEarningsEnglishAndMathsRequestBuilder.Object,
            _mockCreateUnapprovedApprenticeshipLearningRequestBuilder.Object,
            _mockCourseService.Object,
            _mockFurtherApprovalService.Object,
            new LearnerDataEventMapper(),
            _mockLearnerDataCacheService.Object,
            new FeatureFlags { ApprenticeshipCreateDraftLearner = true, ApprenticeshipEarningsGeneration = true });

        _mockCourseService
            .Setup(x => x.GetStandardDetailsById(It.IsAny<string>()))
            .ReturnsAsync(new StandardDetailResponse { ApprenticeshipType = "Apprenticeship" });

        _mockCreateDraftLearningApiPostRequestBuilder
            .Setup(x => x.Build(It.IsAny<long>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<int>(), It.IsAny<LearningType>()))
            .ReturnsAsync(new CreateDraftLearningApiPostRequest(new UpdateLearningRequestBody(), 0));

        var successResponse = new ApiResponse<CreateDraftLearnerApiPutResponse>(
            new CreateDraftLearnerApiPutResponse { Changes = new List<BaseLearnerApiPutResponse.LearningUpdateChanges>() },
            HttpStatusCode.OK,
            string.Empty);

        _mockLearningApiClient
            .Setup(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true))
            .ReturnsAsync(successResponse);

        _mockCreateUnapprovedApprenticeshipLearningRequestBuilder
            .Setup(x => x.Build(It.IsAny<long>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<CreateDraftLearnerApiPutResponse>(), It.IsAny<UpdateLearningRequestBody>()))
            .ReturnsAsync(new PostCreateUnapprovedApprenticeshipLearningRequest(new CreateUnapprovedApprenticeshipLearningRequest()));

        _mockEarningsApiClient
            .Setup(x => x.PostWithResponseCode<object>(It.IsAny<PostCreateUnapprovedApprenticeshipLearningRequest>(), true))
            .ReturnsAsync(new ApiResponse<object>(null, HttpStatusCode.OK, string.Empty));

        _mockFurtherApprovalService
            .Setup(x => x.Resolve(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<BaseLearnerApiPutResponse>()))
            .ReturnsAsync(false);
    }


    [Test]
    public async Task Then_call_is_successful()
    {
        // Arrange
        var command = GetProcessLearnersCommand();

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockMessageSession.Verify(x => x.Publish(It.IsAny<object>(), It.IsAny<PublishOptions>()),
            Times.Once());
    }

    [Test]
    public async Task Then_learner_is_stored_in_the_cache()
    {
        // Arrange
        var command = GetProcessLearnersCommand();

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockLearnerDataCacheService.Verify(x => x.StoreLearner(command.Request, command.Ukprn, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Then_call_is_successful_and_request_fields_maps_to_event()
    {
        // Arrange
        var request = _fixture.Create<CreateLearnerRequest>();
        var command = GetProcessLearnersCommand(request);

        var @event = new LearnerDataEvent();
        _mockMessageSession.Setup(x => x.Publish(It.IsAny<LearnerDataEvent>(), It.IsAny<PublishOptions>()))
            .Callback((object p, PublishOptions o) =>
            {
                @event = (LearnerDataEvent)p;
            });

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        var expectedOnProgramme = request.Delivery.OnProgramme.MinBy(x => x.StartDate)!;
        @event.Should().BeEquivalentTo(new
        {
            ULN = request.Learner.Uln,
            UKPRN = command.Ukprn,
            FirstName = request.Learner.FirstName,
            LastName = request.Learner.LastName,
            Email = request.Learner.Email,
            DoB = request.Learner.Dob,
            StartDate = expectedOnProgramme.StartDate,
            PlannedEndDate = expectedOnProgramme.ExpectedEndDate,
            PercentageLearningToBeDelivered = expectedOnProgramme.PercentageOfTrainingLeft,
            EpaoPrice = expectedOnProgramme.Costs.First().EpaoPrice,
            TrainingPrice = expectedOnProgramme.Costs.First().TrainingPrice,
            AgreementId = expectedOnProgramme.AgreementId,
            IsFlexiJob = expectedOnProgramme.IsFlexiJob!.Value,
            StandardCode = expectedOnProgramme.StandardCode,
            CorrelationId = command.CorrelationId,
            ReceivedDate = command.ReceivedOn,
            ConsumerReference = request.ConsumerReference,
            LearningType = LearningType.Apprenticeship
        });
    }

    [Test]
    public async Task Then_learning_type_is_resolved_from_the_courses_api()
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        var standardCode = command.Request.Delivery.OnProgramme.MinBy(x => x.StartDate)!.StandardCode;

        _mockCourseService
            .Setup(x => x.GetStandardDetailsById(standardCode.ToString()))
            .ReturnsAsync(new StandardDetailResponse { ApprenticeshipType = "FoundationApprenticeship" });

        var @event = new LearnerDataEvent();
        _mockMessageSession.Setup(x => x.Publish(It.IsAny<LearnerDataEvent>(), It.IsAny<PublishOptions>()))
            .Callback((object p, PublishOptions o) =>
            {
                @event = (LearnerDataEvent)p;
            });

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        @event.LearningType.Should().Be(LearningType.FoundationApprenticeship);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Then_the_event_says_whether_the_learner_is_paid_through_our_calc(bool isPaidByDas)
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        var learningKey = Guid.NewGuid();
        MockCreateDraftLearnerPaymentResponse(learningKey, isPaidByDas);
        var @event = CapturePublishedLearnerDataEvent();

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        @event().OnServicePayments.Should().Be(isPaidByDas);
        @event().LearningKey.Should().Be(learningKey);
    }

    [Test]
    public async Task Then_the_event_is_not_sent_as_paid_through_our_calc_when_draft_creation_is_switched_off()
    {
        // Arrange
        var sutWithCreateDraftDisabled = new CreateLearnerCommandHandler(
            _mockLogger.Object,
            _mockMessageSession.Object,
            _mockLearningApiClient.Object,
            _mockCreateDraftLearningApiPostRequestBuilder.Object,
            _mockEarningsApiClient.Object,
            _mockUpdateEarningsOnProgrammeRequestBuilder.Object,
            _mockUpdateEarningsEnglishAndMathsRequestBuilder.Object,
            _mockCreateUnapprovedApprenticeshipLearningRequestBuilder.Object,
            _mockCourseService.Object,
            _mockFurtherApprovalService.Object,
            new LearnerDataEventMapper(),
            _mockLearnerDataCacheService.Object,
            new FeatureFlags { ApprenticeshipCreateDraftLearner = false, ApprenticeshipEarningsGeneration = true });

        var command = GetProcessLearnersCommand();
        MockCreateDraftLearnerPaymentResponse(Guid.NewGuid(), isPaidByDas: true);
        var @event = CapturePublishedLearnerDataEvent();

        // Act
        await sutWithCreateDraftDisabled.Handle(command, CancellationToken.None);

        // Assert
        @event().OnServicePayments.Should().BeFalse();
        @event().LearningKey.Should().BeNull();
    }

    [Test]
    public async Task Then_a_withdrawn_learner_paid_through_our_calc_is_sent_with_the_withdrawal_date()
    {
        // Arrange - the withdrawal is on the return from a break in learning, i.e. the latest item of the apprenticeship
        var withdrawalDate = new DateTime(2026, 3, 1);
        var command = GetProcessLearnersCommandWithBreakInLearning(latest => latest.WithdrawalDate = withdrawalDate);
        MockCreateDraftLearnerPaymentResponse(Guid.NewGuid(), isPaidByDas: true);
        var @event = CapturePublishedLearnerDataEvent();

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        @event().WithdrawalDate.Should().Be(withdrawalDate);
        @event().CompletionDate.Should().BeNull();
    }

    [Test]
    public async Task Then_a_completed_learner_paid_through_our_calc_is_sent_with_the_completion_date()
    {
        // Arrange
        var completionDate = new DateTime(2026, 7, 31);
        var command = GetProcessLearnersCommandWithBreakInLearning(latest => latest.CompletionDate = completionDate);
        MockCreateDraftLearnerPaymentResponse(Guid.NewGuid(), isPaidByDas: true);
        var @event = CapturePublishedLearnerDataEvent();

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        @event().CompletionDate.Should().Be(completionDate);
        @event().WithdrawalDate.Should().BeNull();
    }

    [Test]
    public async Task Then_a_withdrawn_learner_not_paid_through_our_calc_is_sent_without_the_withdrawal_date()
    {
        // Arrange
        var command = GetProcessLearnersCommandWithBreakInLearning(latest => latest.WithdrawalDate = new DateTime(2026, 3, 1));
        MockCreateDraftLearnerPaymentResponse(Guid.NewGuid(), isPaidByDas: false);
        var @event = CapturePublishedLearnerDataEvent();

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        @event().OnServicePayments.Should().BeFalse();
        @event().WithdrawalDate.Should().BeNull();
    }

    private void MockCreateDraftLearnerPaymentResponse(Guid learningKey, bool isPaidByDas)
    {
        _mockLearningApiClient
            .Setup(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true))
            .ReturnsAsync(new ApiResponse<CreateDraftLearnerApiPutResponse>(
                new CreateDraftLearnerApiPutResponse { LearningKey = learningKey, IsPaidByDas = isPaidByDas, Changes = [] },
                HttpStatusCode.OK,
                string.Empty));
    }

    private Func<LearnerDataEvent> CapturePublishedLearnerDataEvent()
    {
        LearnerDataEvent? @event = null;
        _mockMessageSession.Setup(x => x.Publish(It.IsAny<LearnerDataEvent>(), It.IsAny<PublishOptions>()))
            .Callback((object p, PublishOptions o) => @event = (LearnerDataEvent)p);

        return () => @event!;
    }

    private CreateLearnerCommand GetProcessLearnersCommandWithBreakInLearning(Action<CreateLearnerRequest.OnProgrammeDetails> configureLatest)
    {
        var command = GetProcessLearnersCommand();

        var earliest = _fixture.Build<CreateLearnerRequest.OnProgrammeDetails>()
            .With(x => x.StandardCode, 1)
            .With(x => x.AgreementId, "A1")
            .With(x => x.StartDate, new DateTime(2025, 9, 1))
            .With(x => x.WithdrawalDate, (DateTime?)null)
            .With(x => x.CompletionDate, (DateTime?)null)
            .With(x => x.Costs, new List<CostDetails> { _fixture.Create<CostDetails>() })
            .Create();
        var latest = _fixture.Build<CreateLearnerRequest.OnProgrammeDetails>()
            .With(x => x.StandardCode, 1)
            .With(x => x.AgreementId, "A1")
            .With(x => x.StartDate, new DateTime(2026, 1, 1))
            .With(x => x.WithdrawalDate, (DateTime?)null)
            .With(x => x.CompletionDate, (DateTime?)null)
            .Create();
        configureLatest(latest);

        command.Request.Delivery.OnProgramme = [latest, earliest];

        return command;
    }

    [Test]
    public void Then_throws_if_courses_api_returns_an_unrecognised_apprenticeship_type()
    {
        // Arrange
        var command = GetProcessLearnersCommand();

        _mockCourseService
            .Setup(x => x.GetStandardDetailsById(It.IsAny<string>()))
            .ReturnsAsync(new StandardDetailResponse { ApprenticeshipType = "SomethingUnexpected" });

        // Act & Assert
        Assert.ThrowsAsync<InvalidOperationException>(async () => await _sut.Handle(command, CancellationToken.None));
    }

    [Test]
    public void Then_throws_invalid_course_exception_if_courses_api_returns_no_standard()
    {
        // Arrange
        var command = GetProcessLearnersCommand();

        _mockCourseService
            .Setup(x => x.GetStandardDetailsById(It.IsAny<string>()))
            .ReturnsAsync((StandardDetailResponse)null!);

        // Act & Assert
        Assert.ThrowsAsync<InvalidCourseException>(async () => await _sut.Handle(command, CancellationToken.None));
    }

    //[Test]
    //public void Then_throws_exception_if_learner_creation_fails()
    //{
    //    // Arrange
    //    var command = GetProcessLearnersCommand();
    //    var failureResponse = new ApiResponse<CreateDraftLearnerApiPutResponse>(
    //        new CreateDraftLearnerApiPutResponse(),
    //        HttpStatusCode.InternalServerError,
    //        "Internal Error");

    //    _mockLearningApiClient
    //        .Setup(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true))
    //        .ReturnsAsync(failureResponse);

    //    // Act & Assert
    //    Assert.ThrowsAsync<InvalidOperationException>(async () => await _sut.Handle(command, CancellationToken.None));
    //}

    [TestCase(true)]
    [TestCase(false)]
    public async Task Then_reinstates_earnings_if_learner_is_reinstated(bool furtherApprovalRequired)
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        var responseBody = ArrangeReinstatement();
        _mockFurtherApprovalService
            .Setup(x => x.Resolve(command.Ukprn, command.Request.Learner.Uln, responseBody))
            .ReturnsAsync(furtherApprovalRequired);

        var earningsPutRequest = _fixture.Create<UpdateOnProgrammeApiPutRequest>();
        _mockUpdateEarningsOnProgrammeRequestBuilder
            .Setup(x => x.Build(responseBody.LearningKey, command.Request, responseBody, It.IsAny<UpdateLearningRequestBody>(), furtherApprovalRequired))
            .ReturnsAsync(earningsPutRequest);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockUpdateEarningsOnProgrammeRequestBuilder.Verify(x => x.Build(responseBody.LearningKey, command.Request, responseBody, It.IsAny<UpdateLearningRequestBody>(), furtherApprovalRequired), Times.Once);
        _mockEarningsApiClient.Verify(x => x.Put(earningsPutRequest), Times.Once);
    }

    [Test]
    public async Task Then_further_approval_is_resolved_for_a_reinstatement()
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        var responseBody = ArrangeReinstatement();

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockFurtherApprovalService.Verify(x => x.Resolve(command.Ukprn, command.Request.Learner.Uln, responseBody), Times.Once);
    }

    [Test]
    public async Task Then_further_approval_is_resolved_before_earnings_is_updated_for_a_reinstatement()
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        ArrangeReinstatement();
        var calls = new List<string>();

        _mockFurtherApprovalService
            .Setup(x => x.Resolve(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<BaseLearnerApiPutResponse>()))
            .Callback(() => calls.Add("resolve"))
            .ReturnsAsync(false);
        _mockEarningsApiClient
            .Setup(x => x.Put(It.IsAny<UpdateOnProgrammeApiPutRequest>()))
            .Callback(() => calls.Add("earnings"))
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        calls.Should().Equal("resolve", "earnings");
    }

    [Test]
    public async Task Then_further_approval_is_not_resolved_for_a_new_draft()
    {
        // Arrange: the default Learning response has no changes, so a new draft is created
        var command = GetProcessLearnersCommand();

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockFurtherApprovalService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_further_approval_is_not_resolved_if_learner_is_not_reinstated()
    {
        // Arrange: a draft upsert can never need further approval
        var command = GetProcessLearnersCommand();
        _mockLearningApiClient
            .Setup(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true))
            .ReturnsAsync(new ApiResponse<CreateDraftLearnerApiPutResponse>(
                new CreateDraftLearnerApiPutResponse
                {
                    LearningKey = Guid.NewGuid(),
                    Changes = new List<BaseLearnerApiPutResponse.LearningUpdateChanges> { BaseLearnerApiPutResponse.LearningUpdateChanges.PersonalDetails }
                },
                HttpStatusCode.OK,
                string.Empty));

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockFurtherApprovalService.VerifyNoOtherCalls();
    }

    [Test]
    public void Then_the_exception_is_propagated_and_earnings_is_untouched_if_resolving_further_approval_fails()
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        ArrangeReinstatement();
        _mockFurtherApprovalService
            .Setup(x => x.Resolve(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<BaseLearnerApiPutResponse>()))
            .ThrowsAsync(new HttpRequestException("approvals is down"));

        // Act / Assert
        Assert.ThrowsAsync<HttpRequestException>(async () => await _sut.Handle(command, CancellationToken.None));
        _mockEarningsApiClient.Verify(x => x.Put(It.IsAny<UpdateOnProgrammeApiPutRequest>()), Times.Never);
    }

    [Test]
    public async Task Then_a_reinstated_draft_is_sent_to_earnings_as_a_draft()
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        var responseBody = ArrangeReinstatement();
        responseBody.IsApproved = false;

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockCreateUnapprovedApprenticeshipLearningRequestBuilder.Verify(x => x.Build(command.Ukprn, command.Request, responseBody, It.IsAny<UpdateLearningRequestBody>()), Times.Once);
        _mockEarningsApiClient.Verify(x => x.PostWithResponseCode<object>(It.IsAny<PostCreateUnapprovedApprenticeshipLearningRequest>(), true), Times.Once);
        _mockEarningsApiClient.Verify(x => x.Put(It.IsAny<UpdateOnProgrammeApiPutRequest>()), Times.Never);
        _mockFurtherApprovalService.VerifyNoOtherCalls();
    }

    private CreateDraftLearnerApiPutResponse ArrangeReinstatement()
    {
        var responseBody = new CreateDraftLearnerApiPutResponse
        {
            LearningKey = Guid.NewGuid(),
            IsApproved = true,
            Changes = new List<BaseLearnerApiPutResponse.LearningUpdateChanges> { BaseLearnerApiPutResponse.LearningUpdateChanges.Reinstated }
        };

        _mockLearningApiClient
            .Setup(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true))
            .ReturnsAsync(new ApiResponse<CreateDraftLearnerApiPutResponse>(responseBody, HttpStatusCode.OK, string.Empty));

        _mockUpdateEarningsOnProgrammeRequestBuilder
            .Setup(x => x.Build(It.IsAny<Guid>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<BaseLearnerApiPutResponse>(), It.IsAny<UpdateLearningRequestBody>(), It.IsAny<bool>()))
            .ReturnsAsync(_fixture.Create<UpdateOnProgrammeApiPutRequest>());

        return responseBody;
    }

    [Test]
    public async Task Then_does_not_reinstate_earnings_if_learner_is_not_reinstated()
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        var responseBody = new CreateDraftLearnerApiPutResponse
        {
            LearningKey = Guid.NewGuid(),
            Changes = new List<BaseLearnerApiPutResponse.LearningUpdateChanges> { BaseLearnerApiPutResponse.LearningUpdateChanges.PersonalDetails }
        };
        var successResponse = new ApiResponse<CreateDraftLearnerApiPutResponse>(
            responseBody,
            HttpStatusCode.OK,
            string.Empty);

        _mockLearningApiClient
            .Setup(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true))
            .ReturnsAsync(successResponse);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockUpdateEarningsOnProgrammeRequestBuilder.Verify(x => x.Build(It.IsAny<Guid>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<BaseLearnerApiPutResponse>(), It.IsAny<UpdateLearningRequestBody>(), It.IsAny<bool>()), Times.Never);
        _mockEarningsApiClient.Verify(x => x.Put(It.IsAny<UpdateOnProgrammeApiPutRequest>()), Times.Never);
        _mockCreateUnapprovedApprenticeshipLearningRequestBuilder.Verify(x => x.Build(It.IsAny<long>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<CreateDraftLearnerApiPutResponse>(), It.IsAny<UpdateLearningRequestBody>()), Times.Once);
        _mockEarningsApiClient.Verify(x => x.PostWithResponseCode<object>(It.IsAny<PostCreateUnapprovedApprenticeshipLearningRequest>(), true), Times.Once);
    }

    [Test]
    public async Task Then_all_earnings_are_released_when_a_reinstated_learner_has_earnings_sync_forced()
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        var responseBody = MockCreateDraftLearnerResponse(
            BaseLearnerApiPutResponse.LearningUpdateChanges.Reinstated,
            BaseLearnerApiPutResponse.LearningUpdateChanges.ForceEarningsSync);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockEarningsApiClient.Verify(x => x.Put(It.IsAny<UpdateOnProgrammeApiPutRequest>()), Times.Once);
        _mockEarningsApiClient.Verify(x => x.Post(
                It.Is<ReleaseEarningsApiPostRequest>(r =>
                    r.PostUrl.Contains(responseBody.LearningKey.ToString()) &&
                    r.Data.LearnerKey == responseBody.LearnerKey &&
                    r.Data.LearnerRef == command.Request.Learner.LearnerRef &&
                    r.Data.ReleaseType == ReleaseType.All &&
                    r.Data.EnglishAndMathsCourseKeys.Count == 0)),
            Times.Once);
    }

    [Test]
    public async Task Then_earnings_are_not_released_when_a_reinstated_learner_does_not_have_earnings_sync_forced()
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        MockCreateDraftLearnerResponse(BaseLearnerApiPutResponse.LearningUpdateChanges.Reinstated);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockEarningsApiClient.Verify(x => x.Put(It.IsAny<UpdateOnProgrammeApiPutRequest>()), Times.Once);
        _mockEarningsApiClient.Verify(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()), Times.Never);
    }

    [Test]
    public async Task Then_earnings_are_not_released_when_earnings_sync_is_forced_but_the_learner_is_not_reinstated()
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        MockCreateDraftLearnerResponse(BaseLearnerApiPutResponse.LearningUpdateChanges.ForceEarningsSync);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockEarningsApiClient.Verify(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()), Times.Never);
    }

    [TestCase(BaseLearnerApiPutResponse.LearningUpdateChanges.EnglishAndMaths)]
    [TestCase(BaseLearnerApiPutResponse.LearningUpdateChanges.EnglishAndMathsWithdrawal)]
    [TestCase(BaseLearnerApiPutResponse.LearningUpdateChanges.EnglishAndMathsBreaksInLearningUpdated)]
    [TestCase(BaseLearnerApiPutResponse.LearningUpdateChanges.EnglishAndMathsLearningSupport)]
    public async Task Then_english_and_maths_earnings_are_updated_when_a_reinstated_learner_has_english_and_maths_changes(BaseLearnerApiPutResponse.LearningUpdateChanges englishAndMathsChange)
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        var responseBody = MockCreateDraftLearnerResponse(BaseLearnerApiPutResponse.LearningUpdateChanges.Reinstated, englishAndMathsChange);

        var englishAndMathsPutRequest = new UpdateEnglishAndMathsApiPutRequest(responseBody.LearningKey, new UpdateEnglishAndMathsRequest());
        _mockUpdateEarningsEnglishAndMathsRequestBuilder
            .Setup(x => x.Build(responseBody.LearningKey, command.Request, It.IsAny<UpdateLearningRequestBody>()))
            .Returns(englishAndMathsPutRequest);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockUpdateEarningsEnglishAndMathsRequestBuilder.Verify(x => x.Build(responseBody.LearningKey, command.Request, It.IsAny<UpdateLearningRequestBody>()), Times.Once);
        _mockEarningsApiClient.Verify(x => x.Put(englishAndMathsPutRequest), Times.Once);
        _mockEarningsApiClient.Verify(x => x.Put(It.IsAny<UpdateOnProgrammeApiPutRequest>()), Times.Once);
    }

    [Test]
    public async Task Then_english_and_maths_earnings_are_not_updated_when_a_reinstated_learner_has_no_english_and_maths_changes()
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        MockCreateDraftLearnerResponse(BaseLearnerApiPutResponse.LearningUpdateChanges.Reinstated);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockEarningsApiClient.Verify(x => x.Put(It.IsAny<UpdateOnProgrammeApiPutRequest>()), Times.Once);
        _mockUpdateEarningsEnglishAndMathsRequestBuilder.Verify(x => x.Build(It.IsAny<Guid>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<UpdateLearningRequestBody>()), Times.Never);
        _mockEarningsApiClient.Verify(x => x.Put(It.IsAny<UpdateEnglishAndMathsApiPutRequest>()), Times.Never);
    }

    [Test]
    public async Task Then_english_and_maths_earnings_are_not_updated_for_a_new_draft()
    {
        // Arrange: a new draft seeds its English and maths earnings through the create earnings call
        var command = GetProcessLearnersCommand();
        MockCreateDraftLearnerResponse(BaseLearnerApiPutResponse.LearningUpdateChanges.EnglishAndMaths);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockEarningsApiClient.Verify(x => x.PostWithResponseCode<object>(It.IsAny<PostCreateUnapprovedApprenticeshipLearningRequest>(), true), Times.Once);
        _mockUpdateEarningsEnglishAndMathsRequestBuilder.Verify(x => x.Build(It.IsAny<Guid>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<UpdateLearningRequestBody>()), Times.Never);
        _mockEarningsApiClient.Verify(x => x.Put(It.IsAny<UpdateEnglishAndMathsApiPutRequest>()), Times.Never);
    }

    [Test]
    public async Task Then_english_and_maths_earnings_are_updated_before_earnings_are_released_for_a_reinstatement()
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        var responseBody = MockCreateDraftLearnerResponse(
            BaseLearnerApiPutResponse.LearningUpdateChanges.Reinstated,
            BaseLearnerApiPutResponse.LearningUpdateChanges.EnglishAndMaths,
            BaseLearnerApiPutResponse.LearningUpdateChanges.ForceEarningsSync);
        var calls = new List<string>();

        _mockUpdateEarningsEnglishAndMathsRequestBuilder
            .Setup(x => x.Build(It.IsAny<Guid>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<UpdateLearningRequestBody>()))
            .Returns(new UpdateEnglishAndMathsApiPutRequest(responseBody.LearningKey, new UpdateEnglishAndMathsRequest()));
        _mockEarningsApiClient
            .Setup(x => x.Put(It.IsAny<UpdateOnProgrammeApiPutRequest>()))
            .Callback(() => calls.Add("on-programme"))
            .Returns(Task.CompletedTask);
        _mockEarningsApiClient
            .Setup(x => x.Put(It.IsAny<UpdateEnglishAndMathsApiPutRequest>()))
            .Callback(() => calls.Add("english-and-maths"))
            .Returns(Task.CompletedTask);
        _mockEarningsApiClient
            .Setup(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()))
            .Callback(() => calls.Add("release"))
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        calls.Should().Equal("on-programme", "english-and-maths", "release");
    }

    [Test]
    public async Task Then_does_not_reinstate_earnings_if_response_body_is_null()
    {
        // Arrange
        var command = GetProcessLearnersCommand();
        var successResponse = new ApiResponse<CreateDraftLearnerApiPutResponse>(
            null!,
            System.Net.HttpStatusCode.OK,
            string.Empty);

        _mockLearningApiClient
            .Setup(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true))
            .ReturnsAsync(successResponse);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockUpdateEarningsOnProgrammeRequestBuilder.Verify(x => x.Build(It.IsAny<Guid>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<BaseLearnerApiPutResponse>(), It.IsAny<UpdateLearningRequestBody>(), It.IsAny<bool>()), Times.Never);
        _mockEarningsApiClient.Verify(x => x.Put(It.IsAny<UpdateOnProgrammeApiPutRequest>()), Times.Never);
        _mockCreateUnapprovedApprenticeshipLearningRequestBuilder.Verify(x => x.Build(It.IsAny<long>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<CreateDraftLearnerApiPutResponse>(), It.IsAny<UpdateLearningRequestBody>()), Times.Never);
        _mockEarningsApiClient.Verify(x => x.PostWithResponseCode<object>(It.IsAny<PostCreateUnapprovedApprenticeshipLearningRequest>(), true), Times.Never);
    }

    [Test]
    public async Task Then_earnings_are_not_called_when_ApprenticeshipEarningsGeneration_is_false()
    {
        // Arrange
        var sutWithEarningsGenerationDisabled = new CreateLearnerCommandHandler(
            _mockLogger.Object,
            _mockMessageSession.Object,
            _mockLearningApiClient.Object,
            _mockCreateDraftLearningApiPostRequestBuilder.Object,
            _mockEarningsApiClient.Object,
            _mockUpdateEarningsOnProgrammeRequestBuilder.Object,
            _mockUpdateEarningsEnglishAndMathsRequestBuilder.Object,
            _mockCreateUnapprovedApprenticeshipLearningRequestBuilder.Object,
            _mockCourseService.Object,
            _mockFurtherApprovalService.Object,
            new LearnerDataEventMapper(),
            _mockLearnerDataCacheService.Object,
            new FeatureFlags { ApprenticeshipCreateDraftLearner = true, ApprenticeshipEarningsGeneration = false });

        var command = GetProcessLearnersCommand();

        // Act
        await sutWithEarningsGenerationDisabled.Handle(command, CancellationToken.None);

        // Assert - draft learner creation still happens...
        _mockLearningApiClient.Verify(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true), Times.Once);
        _mockMessageSession.Verify(x => x.Publish(It.IsAny<object>(), It.IsAny<PublishOptions>()), Times.Once());

        // ...but no call to Earnings Inner is made
        _mockUpdateEarningsOnProgrammeRequestBuilder.Verify(x => x.Build(It.IsAny<Guid>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<BaseLearnerApiPutResponse>(), It.IsAny<UpdateLearningRequestBody>(), It.IsAny<bool>()), Times.Never);
        _mockEarningsApiClient.Verify(x => x.Put(It.IsAny<UpdateOnProgrammeApiPutRequest>()), Times.Never);
        _mockCreateUnapprovedApprenticeshipLearningRequestBuilder.Verify(x => x.Build(It.IsAny<long>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<CreateDraftLearnerApiPutResponse>(), It.IsAny<UpdateLearningRequestBody>()), Times.Never);
        _mockEarningsApiClient.Verify(x => x.PostWithResponseCode<object>(It.IsAny<PostCreateUnapprovedApprenticeshipLearningRequest>(), true), Times.Never);
    }

    [Test]
    public async Task Then_deletes_omitted_course_from_earnings_when_RemovedLearningKey_present_and_generation_enabled()
    {
        // Arrange
        var removedLearningKey = Guid.NewGuid();
        var responseBody = new CreateDraftLearnerApiPutResponse
        {
            LearningKey = Guid.NewGuid(),
            RemovedLearningKey = removedLearningKey,
            Changes = new List<BaseLearnerApiPutResponse.LearningUpdateChanges>()
        };
        var successResponse = new ApiResponse<CreateDraftLearnerApiPutResponse>(
            responseBody,
            HttpStatusCode.OK,
            string.Empty);

        _mockLearningApiClient
            .Setup(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true))
            .ReturnsAsync(successResponse);

        _mockEarningsApiClient
            .Setup(x => x.DeleteWithResponseCode<NullResponse>(
                It.Is<DeleteLearningRequest>(r => r.LearningKey == removedLearningKey), false))
            .ReturnsAsync(new ApiResponse<NullResponse>(new NullResponse(), HttpStatusCode.NoContent, string.Empty));

        var command = GetProcessLearnersCommand();

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockEarningsApiClient.Verify(x => x.DeleteWithResponseCode<NullResponse>(
            It.Is<DeleteLearningRequest>(r => r.LearningKey == removedLearningKey), false), Times.Once);
    }

    [Test]
    public async Task Then_does_not_call_earnings_delete_when_RemovedLearningKey_is_null()
    {
        // Arrange
        var responseBody = new CreateDraftLearnerApiPutResponse
        {
            LearningKey = Guid.NewGuid(),
            RemovedLearningKey = null,
            Changes = new List<BaseLearnerApiPutResponse.LearningUpdateChanges>()
        };
        var successResponse = new ApiResponse<CreateDraftLearnerApiPutResponse>(
            responseBody,
            HttpStatusCode.OK,
            string.Empty);

        _mockLearningApiClient
            .Setup(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true))
            .ReturnsAsync(successResponse);

        var command = GetProcessLearnersCommand();

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _mockEarningsApiClient.Verify(x => x.DeleteWithResponseCode<NullResponse>(It.IsAny<DeleteLearningRequest>(), false), Times.Never);
    }

    [Test]
    public async Task Then_does_not_call_earnings_delete_when_ApprenticeshipEarningsGeneration_is_false_even_if_RemovedLearningKey_present()
    {
        // Arrange
        var sutWithEarningsGenerationDisabled = new CreateLearnerCommandHandler(
            _mockLogger.Object,
            _mockMessageSession.Object,
            _mockLearningApiClient.Object,
            _mockCreateDraftLearningApiPostRequestBuilder.Object,
            _mockEarningsApiClient.Object,
            _mockUpdateEarningsOnProgrammeRequestBuilder.Object,
            _mockUpdateEarningsEnglishAndMathsRequestBuilder.Object,
            _mockCreateUnapprovedApprenticeshipLearningRequestBuilder.Object,
            _mockCourseService.Object,
            _mockFurtherApprovalService.Object,
            new LearnerDataEventMapper(),
            _mockLearnerDataCacheService.Object,
            new FeatureFlags { ApprenticeshipCreateDraftLearner = true, ApprenticeshipEarningsGeneration = false });

        var responseBody = new CreateDraftLearnerApiPutResponse
        {
            LearningKey = Guid.NewGuid(),
            RemovedLearningKey = Guid.NewGuid(),
            Changes = new List<BaseLearnerApiPutResponse.LearningUpdateChanges>()
        };
        var successResponse = new ApiResponse<CreateDraftLearnerApiPutResponse>(
            responseBody,
            HttpStatusCode.OK,
            string.Empty);

        _mockLearningApiClient
            .Setup(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true))
            .ReturnsAsync(successResponse);

        var command = GetProcessLearnersCommand();

        // Act
        await sutWithEarningsGenerationDisabled.Handle(command, CancellationToken.None);

        // Assert
        _mockEarningsApiClient.Verify(x => x.DeleteWithResponseCode<NullResponse>(It.IsAny<DeleteLearningRequest>(), false), Times.Never);
    }

    [Test]
    public void Then_throws_when_earnings_delete_of_omitted_course_fails()
    {
        // Arrange
        var removedLearningKey = Guid.NewGuid();
        var responseBody = new CreateDraftLearnerApiPutResponse
        {
            LearningKey = Guid.NewGuid(),
            RemovedLearningKey = removedLearningKey,
            Changes = new List<BaseLearnerApiPutResponse.LearningUpdateChanges>()
        };
        var successResponse = new ApiResponse<CreateDraftLearnerApiPutResponse>(
            responseBody,
            HttpStatusCode.OK,
            string.Empty);

        _mockLearningApiClient
            .Setup(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true))
            .ReturnsAsync(successResponse);

        _mockEarningsApiClient
            .Setup(x => x.DeleteWithResponseCode<NullResponse>(
                It.Is<DeleteLearningRequest>(r => r.LearningKey == removedLearningKey), false))
            .ReturnsAsync(new ApiResponse<NullResponse>(null, HttpStatusCode.InternalServerError, string.Empty));

        var command = GetProcessLearnersCommand();

        // Act & Assert
        Assert.ThrowsAsync<InvalidOperationException>(async () => await _sut.Handle(command, CancellationToken.None));
    }

    [Test]
    public async Task Then_EnglishAndMaths_Is_Withdrawn_With_The_Apprenticeship_After_The_Learner_Is_Cached()
    {
        // Arrange
        var withdrawalDate = new DateTime(2027, 2, 10);
        var command = GetProcessLearnersCommand();
        var onProgramme = command.Request.Delivery.OnProgramme.MinBy(x => x.StartDate)!;
        onProgramme.StartDate = new DateTime(2026, 10, 1);
        onProgramme.WithdrawalDate = withdrawalDate;
        onProgramme.PauseDate = null;
        command.Request.Delivery.OnProgramme = [onProgramme];

        var course = _fixture.Create<MathsAndEnglish>();
        course.StartDate = new DateTime(2026, 10, 1);
        course.EndDate = new DateTime(2027, 5, 15);
        course.CompletionDate = null;
        course.WithdrawalDate = null;
        course.PauseDate = null;
        command.Request.Delivery.EnglishAndMaths = [course];

        DateTime? cachedWithdrawalDate = DateTime.MinValue;
        _mockLearnerDataCacheService
            .Setup(x => x.StoreLearner(It.IsAny<CreateLearnerRequest>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .Callback(() => cachedWithdrawalDate = course.WithdrawalDate)
            .Returns(Task.CompletedTask);

        DateTime? withdrawalDateWhenLearningRequestBuilt = null;
        _mockCreateDraftLearningApiPostRequestBuilder
            .Setup(x => x.Build(It.IsAny<long>(), It.IsAny<CreateLearnerRequest>(), It.IsAny<int>(), It.IsAny<LearningType>()))
            .Callback(() => withdrawalDateWhenLearningRequestBuilt = course.WithdrawalDate)
            .ReturnsAsync(new CreateDraftLearningApiPostRequest(new UpdateLearningRequestBody(), 0));

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        cachedWithdrawalDate.Should().BeNull();
        withdrawalDateWhenLearningRequestBuilt.Should().Be(withdrawalDate);
    }

    private CreateLearnerCommand GetProcessLearnersCommand(CreateLearnerRequest? createLearnerRequest = null)
    {
        var command = _fixture.Create<CreateLearnerCommand>();
        if (createLearnerRequest != null)
        {
            command.Request = createLearnerRequest;
        }

        command.Request.Learner.Uln = _fixture.Create<long>();
        command.Request.Delivery.OnProgramme.MinBy(x => x.StartDate)!.Costs = new List<CostDetails> { _fixture.Create<CostDetails>() };

        return command;
    }

    private CreateDraftLearnerApiPutResponse MockCreateDraftLearnerResponse(params BaseLearnerApiPutResponse.LearningUpdateChanges[] changes)
    {
        var responseBody = new CreateDraftLearnerApiPutResponse
        {
            LearnerKey = Guid.NewGuid(),
            LearningKey = Guid.NewGuid(),
            IsApproved = changes.Contains(BaseLearnerApiPutResponse.LearningUpdateChanges.Reinstated),
            Changes = changes.ToList()
        };

        _mockLearningApiClient
            .Setup(x => x.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(It.IsAny<CreateDraftLearningApiPostRequest>(), true))
            .ReturnsAsync(new ApiResponse<CreateDraftLearnerApiPutResponse>(responseBody, HttpStatusCode.OK, string.Empty));

        return responseBody;
    }
}