using AutoFixture;
using Microsoft.Extensions.Logging;
using NServiceBus;
using SFA.DAS.Common.Domain.Types;
using SFA.DAS.LearnerData.Application.UpdateLearner;
using SFA.DAS.LearnerData.Events;
using SFA.DAS.LearnerData.Requests;
using SFA.DAS.LearnerData.Requests.EarningsInner;
using SFA.DAS.LearnerData.Requests.LearningInner;
using SFA.DAS.LearnerData.Responses.LearningInner;
using SFA.DAS.LearnerData.Services;
using SFA.DAS.Learning.Types;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.SharedOuterApi.Types.InnerApi.Responses.Courses;
using SFA.DAS.Apim.Shared.Models;
using System.Net;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.LearnerData.Configuration;
using SFA.DAS.LearnerData.Responses.CommitmentsInner;
using SFA.DAS.LearnerData.Enums;
using SFA.DAS.LearnerData.Responses.EarningsInner;

namespace SFA.DAS.LearnerData.UnitTests.Application.UpdateLearner;

public class WhenHandlingUpdateLearnerCommand
{
    private Fixture _fixture;

#pragma warning disable CS8618 // Non-nullable field, instantiated in SetUp method
    private Mock<ILearningApiClient<LearningApiConfiguration>> _learningApiClient;
    private Mock<IEarningsApiClient<EarningsApiConfiguration>> _earningsApiClient;
    private Mock<IUpdateLearningPutRequestBuilder> _updateLearningPutRequestBuilder;
    private Mock<IUpdateEarningsOnProgrammeRequestBuilder> _updateEarningsOnProgrammeRequestBuilder;
    private Mock<IUpdateEarningsEnglishAndMathsRequestBuilder> _updateEarningsEnglishAndMathsRequestBuilder;
    private Mock<IFurtherApprovalService> _furtherApprovalService;
    private Mock<ILearnerDataCacheService> _distributedCache;
    private Mock<ILogger<UpdateLearnerCommandHandler>> _logger;
    private Mock<IMessageSession> _messageSession;
    private Mock<IApprovedApprenticeshipExistsChecker> _approvedApprenticeshipExistsChecker;
    private Mock<ICourseService> _courseService;
    private Mock<ILearnerDataEventMapper> _learnerDataEventMapper;
    private FeatureFlags _featureFlags;
    private UpdateLearnerCommandHandler _sut;
#pragma warning restore CS8618 // Non-nullable field, instantiated in SetUp method

    [SetUp]
    public void Setup()
    {
        _fixture = new Fixture();
        _fixture.Customize(new JsonNodeCustomization());
        // Otherwise a random true would tell Earnings that further approval is required in tests that are not about it
        _fixture.Customize<UpdateLearnerApiPutResponse>(x => x.With(r => r.FurtherApprovalNeeded, false));
        _learningApiClient = new Mock<ILearningApiClient<LearningApiConfiguration>>();
        _earningsApiClient = new Mock<IEarningsApiClient<EarningsApiConfiguration>>();
        _updateLearningPutRequestBuilder = new Mock<IUpdateLearningPutRequestBuilder>();
        _updateEarningsOnProgrammeRequestBuilder = new Mock<IUpdateEarningsOnProgrammeRequestBuilder>();
        _updateEarningsEnglishAndMathsRequestBuilder = new Mock<IUpdateEarningsEnglishAndMathsRequestBuilder>();
        _furtherApprovalService = new Mock<IFurtherApprovalService>();
        _distributedCache = new Mock<ILearnerDataCacheService>();
        _logger = new Mock<ILogger<UpdateLearnerCommandHandler>>();
        _messageSession = new Mock<IMessageSession>();
        _approvedApprenticeshipExistsChecker = new Mock<IApprovedApprenticeshipExistsChecker>();
        _courseService = new Mock<ICourseService>();
        _learnerDataEventMapper = new Mock<ILearnerDataEventMapper>();
        _featureFlags = new FeatureFlags { ApprenticeshipUpdateLearner = true };
        _sut = new UpdateLearnerCommandHandler(
            _logger.Object,
            _learningApiClient.Object,
            _earningsApiClient.Object,
            _updateLearningPutRequestBuilder.Object,
            _updateEarningsOnProgrammeRequestBuilder.Object,
            _updateEarningsEnglishAndMathsRequestBuilder.Object,
            _furtherApprovalService.Object,
            _distributedCache.Object,
            _messageSession.Object,
            _approvedApprenticeshipExistsChecker.Object,
            _courseService.Object,
            _learnerDataEventMapper.Object,
            _featureFlags);

        _approvedApprenticeshipExistsChecker
            .Setup(x => x.Exists(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateTime>()))
            .ReturnsAsync(true);

        _furtherApprovalService
            .Setup(x => x.Resolve(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<BaseLearnerApiPutResponse>()))
            .ReturnsAsync(false);
    }

    [Test]
    public async Task Then_Learning_Is_Updated()
    {
        //Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        MockLearningApiResponse();
        var apiPutRequest = MockLearningPutRequestBuilder(command);

        //Act
        await _sut.Handle(command, CancellationToken.None);

        //Assert
        _learningApiClient.Verify(x =>
            x.PutWithResponseCode<UpdateLearningRequestBody, UpdateLearnerApiPutResponse>(apiPutRequest));
    }

    [Test]
    public async Task Then_Learning_Is_Not_Called_When_FeatureToggle_Is_Off()
    {
        // Arrange
        _featureFlags.ApprenticeshipUpdateLearner = false;
        var command = _fixture.Create<UpdateLearnerCommand>();

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _learningApiClient.VerifyNoOtherCalls();
        _earningsApiClient.VerifyNoOtherCalls();
        _distributedCache.Verify(x => x.StoreLearner(command.UpdateLearnerRequest, command.Ukprn, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Then_LearnerDataEvent_Is_Still_Published_When_FeatureToggle_Is_Off()
    {
        // Arrange
        _featureFlags.ApprenticeshipUpdateLearner = false;
        var onProgramme = BuildOnProgramme(standardCode: 1, agreementId: "A1", startDate: new DateTime(2025, 9, 1));
        var command = BuildCommand(onProgramme);

        _approvedApprenticeshipExistsChecker
            .Setup(x => x.Exists(command.Ukprn, command.UpdateLearnerRequest.Learner.Uln.ToString(), 1, new DateTime(2025, 9, 1)))
            .ReturnsAsync(false);

        _courseService.Setup(x => x.GetStandardDetailsById("1"))
            .ReturnsAsync(new StandardDetailResponse { ApprenticeshipType = "Apprenticeship" });

        var evt = _fixture.Create<LearnerDataEvent>();
        _learnerDataEventMapper
            .Setup(x => x.Build(command.Ukprn, command.UpdateLearnerRequest.Learner, onProgramme, onProgramme, LearningType.Apprenticeship, command.CorrelationId, command.ReceivedOn, command.UpdateLearnerRequest.ConsumerReference, null, false))
            .Returns(evt);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _messageSession.Verify(x => x.Publish(evt, It.IsAny<PublishOptions>()), Times.Once);
        _learningApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_Earnings_Is_Not_Updated_If_No_Changes()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        MockLearningApiResponse(_learningApiClient, new UpdateLearnerApiPutResponse(), HttpStatusCode.OK);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_Earnings_Is_Not_Updated_If_Only_The_Withdrawal_Reason_Changed()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        var updateLearningApiResponse = _fixture.Create<UpdateLearnerApiPutResponse>();
        updateLearningApiResponse.Changes.Clear();
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.WithdrawalReasonChanged);

        MockLearningApiResponse(_learningApiClient, updateLearningApiResponse, HttpStatusCode.OK);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_Throws_Error_If_Learner_Update_Fails()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        MockLearningApiResponse(_learningApiClient, new UpdateLearnerApiPutResponse(), HttpStatusCode.InternalServerError, "error");

        // Act/Assert
        Assert.ThrowsAsync<Exception>(async () => await _sut.Handle(command, CancellationToken.None));
    }


    [Test]
    public async Task Then_Earnings_Is_Updated_With_OnProgrammeUpdates()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        var updateOnProgPutRequest = _fixture.Create<UpdateOnProgrammeApiPutRequest>();

        var updateLearningApiResponse = _fixture.Create<UpdateLearnerApiPutResponse>();
        updateLearningApiResponse.Changes.Clear();
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.CompletionDate); // on-prog change

        MockLearningApiResponse(_learningApiClient, updateLearningApiResponse, HttpStatusCode.OK);
        var apiPutRequest = MockLearningPutRequestBuilder(command);

        _updateEarningsOnProgrammeRequestBuilder.Setup(x => x.Build(command.UpdateLearnerRequest, updateLearningApiResponse, apiPutRequest.Data, false))
            .ReturnsAsync(updateOnProgPutRequest);

        _earningsApiClient.Setup(x => x.PutWithResponseCode<UpdateOnProgrammeRequest, UpdateOnProgrammeEarningsApiPutResponse>(It.IsAny<UpdateOnProgrammeApiPutRequest>()))
            .ReturnsAsync(new ApiResponse<UpdateOnProgrammeEarningsApiPutResponse>(new UpdateOnProgrammeEarningsApiPutResponse{HasNewEarningsProfileVersionBeenGenerated = true}, HttpStatusCode.OK, ""));

        _earningsApiClient.Setup(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()))
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        //Assert
        _earningsApiClient.Verify(x => x.PutWithResponseCode<UpdateOnProgrammeRequest, UpdateOnProgrammeEarningsApiPutResponse>(
                It.Is<UpdateOnProgrammeApiPutRequest>(r => r == updateOnProgPutRequest)),
            Times.Once);

        _earningsApiClient.Verify(x => x.Post(
                It.Is<ReleaseEarningsApiPostRequest>(r =>
                    r.Data.LearnerKey == command.LearnerKey &&
                    r.Data.LearnerRef == command.UpdateLearnerRequest.Learner.LearnerRef &&
                    r.Data.ReleaseType == ReleaseType.OnProgramme &&
                    r.Data.EnglishAndMathsCourseKeys.Count == 0)),
            Times.Once);

        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_Earnings_Is_Updated_With_OnProgrammeLearningSupport_Updates()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        var updateOnProgPutRequest = _fixture.Create<UpdateOnProgrammeApiPutRequest>();

        var updateLearningApiResponse = _fixture.Create<UpdateLearnerApiPutResponse>();
        updateLearningApiResponse.Changes.Clear();
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.OnprogrammeLearningSupport);

        MockLearningApiResponse(_learningApiClient, updateLearningApiResponse, HttpStatusCode.OK);
        var apiPutRequest = MockLearningPutRequestBuilder(command);

        _updateEarningsOnProgrammeRequestBuilder.Setup(x => x.Build(command.UpdateLearnerRequest, updateLearningApiResponse, apiPutRequest.Data, false))
            .ReturnsAsync(updateOnProgPutRequest);

        _earningsApiClient.Setup(x => x.PutWithResponseCode<UpdateOnProgrammeRequest, UpdateOnProgrammeEarningsApiPutResponse>(It.IsAny<UpdateOnProgrammeApiPutRequest>()))
            .ReturnsAsync(new ApiResponse<UpdateOnProgrammeEarningsApiPutResponse>(new UpdateOnProgrammeEarningsApiPutResponse { HasNewEarningsProfileVersionBeenGenerated = true }, HttpStatusCode.OK, ""));

        _earningsApiClient.Setup(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()))
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        //Assert
        _earningsApiClient.Verify(x => x.PutWithResponseCode<UpdateOnProgrammeRequest, UpdateOnProgrammeEarningsApiPutResponse>(
                It.Is<UpdateOnProgrammeApiPutRequest>(r => r == updateOnProgPutRequest)),
            Times.Once);

        _earningsApiClient.Verify(x => x.Post(
                It.Is<ReleaseEarningsApiPostRequest>(r =>
                    r.Data.LearnerKey == command.LearnerKey &&
                    r.Data.LearnerRef == command.UpdateLearnerRequest.Learner.LearnerRef &&
                    r.Data.ReleaseType == ReleaseType.OnProgramme &&
                    r.Data.EnglishAndMathsCourseKeys.Count == 0)),
            Times.Once);

        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_Earnings_Is_Updated_With_EnglishAndMathsLearningSupport_Updates()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        var englishAndMathsApiPutRequest = _fixture.Create<UpdateEnglishAndMathsApiPutRequest>();
        var englishAndMathsResponse = _fixture.Create<UpdateEnglishAndMathsEarningsApiPutResponse>();

        var updateLearningApiResponse = _fixture.Create<UpdateLearnerApiPutResponse>();
        updateLearningApiResponse.Changes.Clear();
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.EnglishAndMathsLearningSupport); // LSF change

        MockLearningApiResponse(_learningApiClient, updateLearningApiResponse, HttpStatusCode.OK);
        var apiPutRequest = MockLearningPutRequestBuilder(command);

        _updateEarningsEnglishAndMathsRequestBuilder.Setup(x => x.Build(command, updateLearningApiResponse, apiPutRequest))
            .Returns(englishAndMathsApiPutRequest);

        _earningsApiClient.Setup(x => x.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(It.IsAny<UpdateEnglishAndMathsApiPutRequest>()))
            .ReturnsAsync(new ApiResponse<UpdateEnglishAndMathsEarningsApiPutResponse>(englishAndMathsResponse, HttpStatusCode.OK, ""));

        _earningsApiClient.Setup(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()))
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        //Assert
        _earningsApiClient.Verify(x => x.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(
                It.Is<UpdateEnglishAndMathsApiPutRequest>(r => r == englishAndMathsApiPutRequest)),
            Times.Once);

        _earningsApiClient.Verify(x => x.Post(
                It.Is<ReleaseEarningsApiPostRequest>(r =>
                    r.Data.LearnerKey == command.LearnerKey &&
                    r.Data.LearnerRef == command.UpdateLearnerRequest.Learner.LearnerRef &&
                    r.Data.ReleaseType == ReleaseType.FunctionalSkill &&
                    r.Data.EnglishAndMathsCourseKeys.SequenceEqual(englishAndMathsResponse.GetUpdatedCourseKeys()))),
            Times.Once);

        _earningsApiClient.Verify(x => x.Post(
            It.IsAny<ReleaseEarningsApiPostRequest>()), Times.Once);

        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_Earnings_Is_Updated_With_EnglishAndMaths_Updates()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        var englishAndMathsApiPutRequest = _fixture.Create<UpdateEnglishAndMathsApiPutRequest>();
        var englishAndMathsResponse = _fixture.Create<UpdateEnglishAndMathsEarningsApiPutResponse>();

        var updateLearningApiResponse = _fixture.Create<UpdateLearnerApiPutResponse>();
        updateLearningApiResponse.Changes.Clear();
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.EnglishAndMaths); // E&M change

        MockLearningApiResponse(_learningApiClient, updateLearningApiResponse, HttpStatusCode.OK);
        var apiPutRequest = MockLearningPutRequestBuilder(command);

        _updateEarningsEnglishAndMathsRequestBuilder.Setup(x => x.Build(command, updateLearningApiResponse, apiPutRequest))
            .Returns(englishAndMathsApiPutRequest);

        _earningsApiClient.Setup(x => x.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(It.IsAny<UpdateEnglishAndMathsApiPutRequest>()))
            .ReturnsAsync(new ApiResponse<UpdateEnglishAndMathsEarningsApiPutResponse>(englishAndMathsResponse, HttpStatusCode.OK, ""));

        _earningsApiClient.Setup(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()))
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        //Assert
        _earningsApiClient.Verify(x => x.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(
                It.Is<UpdateEnglishAndMathsApiPutRequest>(r => r == englishAndMathsApiPutRequest)),
            Times.Once);

        _earningsApiClient.Verify(x => x.Post(
                It.Is<ReleaseEarningsApiPostRequest>(r =>
                    r.Data.LearnerKey == command.LearnerKey &&
                    r.Data.LearnerRef == command.UpdateLearnerRequest.Learner.LearnerRef &&
                    r.Data.ReleaseType == ReleaseType.FunctionalSkill &&
                    r.Data.EnglishAndMathsCourseKeys.SequenceEqual(englishAndMathsResponse.GetUpdatedCourseKeys()))),
            Times.Once);

        _earningsApiClient.Verify(x => x.Post(
                It.IsAny<ReleaseEarningsApiPostRequest>()), Times.Once);

        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_Earnings_Are_Not_Released_When_No_EnglishAndMaths_Courses_Have_Changed()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        var englishAndMathsApiPutRequest = _fixture.Create<UpdateEnglishAndMathsApiPutRequest>();

        var updateLearningApiResponse = _fixture.Create<UpdateLearnerApiPutResponse>();
        updateLearningApiResponse.Changes.Clear();
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.EnglishAndMaths);

        MockLearningApiResponse(_learningApiClient, updateLearningApiResponse, HttpStatusCode.OK);
        var apiPutRequest = MockLearningPutRequestBuilder(command);

        _updateEarningsEnglishAndMathsRequestBuilder.Setup(x => x.Build(command, updateLearningApiResponse, apiPutRequest))
            .Returns(englishAndMathsApiPutRequest);

        _earningsApiClient.Setup(x => x.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(It.IsAny<UpdateEnglishAndMathsApiPutRequest>()))
            .ReturnsAsync(new ApiResponse<UpdateEnglishAndMathsEarningsApiPutResponse>(new UpdateEnglishAndMathsEarningsApiPutResponse(), HttpStatusCode.OK, ""));

        // Act
        await _sut.Handle(command, CancellationToken.None);

        //Assert
        _earningsApiClient.Verify(x => x.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(
                It.Is<UpdateEnglishAndMathsApiPutRequest>(r => r == englishAndMathsApiPutRequest)),
            Times.Once);

        _earningsApiClient.Verify(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()), Times.Never);

        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_All_Earnings_Are_Released_With_OnProgramme_And_EnglishAndMaths_Updates()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        var updateOnProgPutRequest = _fixture.Create<UpdateOnProgrammeApiPutRequest>();
        var englishAndMathsApiPutRequest = _fixture.Create<UpdateEnglishAndMathsApiPutRequest>();
        var englishAndMathsResponse = _fixture.Create<UpdateEnglishAndMathsEarningsApiPutResponse>();

        var updateLearningApiResponse = _fixture.Create<UpdateLearnerApiPutResponse>();
        updateLearningApiResponse.Changes.Clear();
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.CompletionDate);
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.EnglishAndMaths);

        MockLearningApiResponse(_learningApiClient, updateLearningApiResponse, HttpStatusCode.OK);
        var apiPutRequest = MockLearningPutRequestBuilder(command);

        _updateEarningsOnProgrammeRequestBuilder.Setup(x => x.Build(command.UpdateLearnerRequest, updateLearningApiResponse, apiPutRequest.Data, false))
            .ReturnsAsync(updateOnProgPutRequest);

        _updateEarningsEnglishAndMathsRequestBuilder.Setup(x => x.Build(command, updateLearningApiResponse, apiPutRequest))
            .Returns(englishAndMathsApiPutRequest);

        _earningsApiClient.Setup(x => x.PutWithResponseCode<UpdateOnProgrammeRequest, UpdateOnProgrammeEarningsApiPutResponse>(It.IsAny<UpdateOnProgrammeApiPutRequest>()))
            .ReturnsAsync(new ApiResponse<UpdateOnProgrammeEarningsApiPutResponse>(new UpdateOnProgrammeEarningsApiPutResponse { HasNewEarningsProfileVersionBeenGenerated = true }, HttpStatusCode.OK, ""));

        _earningsApiClient.Setup(x => x.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(It.IsAny<UpdateEnglishAndMathsApiPutRequest>()))
            .ReturnsAsync(new ApiResponse<UpdateEnglishAndMathsEarningsApiPutResponse>(englishAndMathsResponse, HttpStatusCode.OK, ""));

        _earningsApiClient.Setup(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()))
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        //Assert
        _earningsApiClient.Verify(x => x.PutWithResponseCode<UpdateOnProgrammeRequest, UpdateOnProgrammeEarningsApiPutResponse>(
                It.Is<UpdateOnProgrammeApiPutRequest>(r => r == updateOnProgPutRequest)),
            Times.Once);

        _earningsApiClient.Verify(x => x.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(
                It.Is<UpdateEnglishAndMathsApiPutRequest>(r => r == englishAndMathsApiPutRequest)),
            Times.Once);

        _earningsApiClient.Verify(x => x.Post(
                It.Is<ReleaseEarningsApiPostRequest>(r =>
                    r.Data.ReleaseType == ReleaseType.All &&
                    r.Data.EnglishAndMathsCourseKeys.SequenceEqual(englishAndMathsResponse.GetUpdatedCourseKeys()))),
            Times.Once);

        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_All_Earnings_Are_Released_When_Earnings_Sync_Is_Forced()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        var updateLearningApiResponse = _fixture.Create<UpdateLearnerApiPutResponse>();
        updateLearningApiResponse.Changes.Clear();
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.ForceEarningsSync);

        MockLearningApiResponse(_learningApiClient, updateLearningApiResponse, HttpStatusCode.OK);
        MockLearningPutRequestBuilder(command);

        _earningsApiClient.Setup(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()))
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        //Assert
        _earningsApiClient.Verify(x => x.Post(
                It.Is<ReleaseEarningsApiPostRequest>(r =>
                    r.Data.LearnerKey == command.LearnerKey &&
                    r.Data.LearnerRef == command.UpdateLearnerRequest.Learner.LearnerRef &&
                    r.Data.ReleaseType == ReleaseType.All &&
                    r.Data.EnglishAndMathsCourseKeys.Count == 0)),
            Times.Once);

        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_A_Single_Release_Of_All_Earnings_Is_Made_When_Earnings_Sync_Is_Forced_With_An_OnProgramme_Change()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        var updateOnProgPutRequest = _fixture.Create<UpdateOnProgrammeApiPutRequest>();

        var updateLearningApiResponse = _fixture.Create<UpdateLearnerApiPutResponse>();
        updateLearningApiResponse.Changes.Clear();
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.CompletionDate);
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.ForceEarningsSync);

        MockLearningApiResponse(_learningApiClient, updateLearningApiResponse, HttpStatusCode.OK);
        var apiPutRequest = MockLearningPutRequestBuilder(command);

        _updateEarningsOnProgrammeRequestBuilder.Setup(x => x.Build(command.UpdateLearnerRequest, updateLearningApiResponse, apiPutRequest.Data, false))
            .ReturnsAsync(updateOnProgPutRequest);

        _earningsApiClient.Setup(x => x.PutWithResponseCode<UpdateOnProgrammeRequest, UpdateOnProgrammeEarningsApiPutResponse>(It.IsAny<UpdateOnProgrammeApiPutRequest>()))
            .ReturnsAsync(new ApiResponse<UpdateOnProgrammeEarningsApiPutResponse>(new UpdateOnProgrammeEarningsApiPutResponse { HasNewEarningsProfileVersionBeenGenerated = true }, HttpStatusCode.OK, ""));

        _earningsApiClient.Setup(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()))
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        //Assert
        _earningsApiClient.Verify(x => x.PutWithResponseCode<UpdateOnProgrammeRequest, UpdateOnProgrammeEarningsApiPutResponse>(
                It.Is<UpdateOnProgrammeApiPutRequest>(r => r == updateOnProgPutRequest)),
            Times.Once);

        _earningsApiClient.Verify(x => x.Post(
                It.Is<ReleaseEarningsApiPostRequest>(r =>
                    r.Data.ReleaseType == ReleaseType.All &&
                    r.Data.EnglishAndMathsCourseKeys.Count == 0)),
            Times.Once);

        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_Removed_EnglishAndMaths_Courses_Are_Also_Released_When_Earnings_Sync_Is_Forced()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        var englishAndMathsApiPutRequest = _fixture.Create<UpdateEnglishAndMathsApiPutRequest>();
        var removedCourseKey = Guid.NewGuid();
        var englishAndMathsResponse = new UpdateEnglishAndMathsEarningsApiPutResponse
        {
            CreatedCourseKeys = [Guid.NewGuid()],
            ChangedCourseKeys = [Guid.NewGuid()],
            RemovedCourseKeys = [removedCourseKey]
        };

        var updateLearningApiResponse = _fixture.Create<UpdateLearnerApiPutResponse>();
        updateLearningApiResponse.Changes.Clear();
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.EnglishAndMaths);
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.ForceEarningsSync);

        MockLearningApiResponse(_learningApiClient, updateLearningApiResponse, HttpStatusCode.OK);
        var apiPutRequest = MockLearningPutRequestBuilder(command);

        _updateEarningsEnglishAndMathsRequestBuilder.Setup(x => x.Build(command, updateLearningApiResponse, apiPutRequest))
            .Returns(englishAndMathsApiPutRequest);

        _earningsApiClient.Setup(x => x.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(It.IsAny<UpdateEnglishAndMathsApiPutRequest>()))
            .ReturnsAsync(new ApiResponse<UpdateEnglishAndMathsEarningsApiPutResponse>(englishAndMathsResponse, HttpStatusCode.OK, ""));

        _earningsApiClient.Setup(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()))
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        //Assert
        _earningsApiClient.Verify(x => x.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(
                It.Is<UpdateEnglishAndMathsApiPutRequest>(r => r == englishAndMathsApiPutRequest)),
            Times.Once);

        _earningsApiClient.Verify(x => x.Post(
                It.Is<ReleaseEarningsApiPostRequest>(r =>
                    r.Data.ReleaseType == ReleaseType.All &&
                    r.Data.EnglishAndMathsCourseKeys.Count == 0)),
            Times.Once);

        _earningsApiClient.Verify(x => x.Post(
                It.Is<ReleaseEarningsApiPostRequest>(r =>
                    r.Data.LearnerKey == command.LearnerKey &&
                    r.Data.LearnerRef == command.UpdateLearnerRequest.Learner.LearnerRef &&
                    r.Data.ReleaseType == ReleaseType.FunctionalSkill &&
                    r.Data.EnglishAndMathsCourseKeys.SequenceEqual(new[] { removedCourseKey }))),
            Times.Once);

        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_A_Single_Release_Of_All_Earnings_Is_Made_When_Earnings_Sync_Is_Forced_With_No_Removed_EnglishAndMaths_Courses()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();

        var englishAndMathsApiPutRequest = _fixture.Create<UpdateEnglishAndMathsApiPutRequest>();
        var englishAndMathsResponse = new UpdateEnglishAndMathsEarningsApiPutResponse
        {
            CreatedCourseKeys = [Guid.NewGuid()],
            ChangedCourseKeys = [Guid.NewGuid()]
        };

        var updateLearningApiResponse = _fixture.Create<UpdateLearnerApiPutResponse>();
        updateLearningApiResponse.Changes.Clear();
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.EnglishAndMaths);
        updateLearningApiResponse.Changes.Add(UpdateLearnerApiPutResponse.LearningUpdateChanges.ForceEarningsSync);

        MockLearningApiResponse(_learningApiClient, updateLearningApiResponse, HttpStatusCode.OK);
        var apiPutRequest = MockLearningPutRequestBuilder(command);

        _updateEarningsEnglishAndMathsRequestBuilder.Setup(x => x.Build(command, updateLearningApiResponse, apiPutRequest))
            .Returns(englishAndMathsApiPutRequest);

        _earningsApiClient.Setup(x => x.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(It.IsAny<UpdateEnglishAndMathsApiPutRequest>()))
            .ReturnsAsync(new ApiResponse<UpdateEnglishAndMathsEarningsApiPutResponse>(englishAndMathsResponse, HttpStatusCode.OK, ""));

        _earningsApiClient.Setup(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()))
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        //Assert
        _earningsApiClient.Verify(x => x.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(
                It.Is<UpdateEnglishAndMathsApiPutRequest>(r => r == englishAndMathsApiPutRequest)),
            Times.Once);

        _earningsApiClient.Verify(x => x.Post(It.IsAny<ReleaseEarningsApiPostRequest>()), Times.Once);

        _earningsApiClient.Verify(x => x.Post(
                It.Is<ReleaseEarningsApiPostRequest>(r =>
                    r.Data.ReleaseType == ReleaseType.All &&
                    r.Data.EnglishAndMathsCourseKeys.Count == 0)),
            Times.Once);

        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public void Then_Updated_EnglishAndMaths_Course_Keys_Are_Combined_Without_Duplicates()
    {
        // Arrange
        var createdKey = Guid.NewGuid();
        var changedKey = Guid.NewGuid();
        var removedKey = Guid.NewGuid();
        var reinstatedKey = Guid.NewGuid();

        var response = new UpdateEnglishAndMathsEarningsApiPutResponse
        {
            CreatedCourseKeys = [createdKey],
            ChangedCourseKeys = [changedKey, createdKey],
            RemovedCourseKeys = [removedKey],
            ReinstatedCourseKeys = [reinstatedKey]
        };

        // Act
        var result = response.GetUpdatedCourseKeys();

        // Assert
        result.Should().BeEquivalentTo(new[] { createdKey, changedKey, removedKey, reinstatedKey });
    }

    [Test]
    public async Task Then_Publishes_A_LearnerDataEvent_When_No_Approved_Apprenticeship_Exists()
    {
        // Arrange
        var onProgramme = BuildOnProgramme(standardCode: 1, agreementId: "A1", startDate: new DateTime(2025, 9, 1));
        var command = BuildCommand(onProgramme);
        MockLearningApiResponse();
        MockLearningPutRequestBuilder(command);

        _approvedApprenticeshipExistsChecker
            .Setup(x => x.Exists(command.Ukprn, command.UpdateLearnerRequest.Learner.Uln.ToString(), 1, new DateTime(2025, 9, 1)))
            .ReturnsAsync(false);

        _courseService.Setup(x => x.GetStandardDetailsById("1"))
            .ReturnsAsync(new StandardDetailResponse { ApprenticeshipType = "Apprenticeship" });

        var evt = _fixture.Create<LearnerDataEvent>();
        _learnerDataEventMapper
            .Setup(x => x.Build(command.Ukprn, command.UpdateLearnerRequest.Learner, onProgramme, onProgramme, LearningType.Apprenticeship, command.CorrelationId, command.ReceivedOn, command.UpdateLearnerRequest.ConsumerReference, Guid.Empty, false))
            .Returns(evt);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _messageSession.Verify(x => x.Publish(evt, It.IsAny<PublishOptions>()), Times.Once);
    }

    [Test]
    public async Task Then_Does_Not_Publish_A_LearnerDataEvent_When_An_Approved_Apprenticeship_Already_Exists()
    {
        // Arrange
        var onProgramme = BuildOnProgramme(standardCode: 1, agreementId: "A1", startDate: new DateTime(2025, 9, 1));
        var command = BuildCommand(onProgramme);
        MockLearningApiResponse();
        MockLearningPutRequestBuilder(command);

        _approvedApprenticeshipExistsChecker
            .Setup(x => x.Exists(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateTime>()))
            .ReturnsAsync(true);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _messageSession.VerifyNoOtherCalls();
        _courseService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_Returns_From_BreakInLearning_Do_Not_Result_In_An_Extra_LearnerDataEvent()
    {
        // Arrange - two OnProgs with the same StandardCode and AgreementId - Apprenticeship plus BiL return
        var earlierOnProgramme = BuildOnProgramme(standardCode: 1, agreementId: "A1", startDate: new DateTime(2025, 9, 1));
        var laterOnProgramme = BuildOnProgramme(standardCode: 1, agreementId: "A1", startDate: new DateTime(2026, 1, 1));
        var command = BuildCommand(earlierOnProgramme, laterOnProgramme);
        MockLearningApiResponse();
        MockLearningPutRequestBuilder(command);

        _approvedApprenticeshipExistsChecker
            .Setup(x => x.Exists(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateTime>()))
            .ReturnsAsync(false);

        _courseService.Setup(x => x.GetStandardDetailsById("1"))
            .ReturnsAsync(new StandardDetailResponse { ApprenticeshipType = "Apprenticeship" });

        var evt = _fixture.Create<LearnerDataEvent>();
        _learnerDataEventMapper
            .Setup(x => x.Build(command.Ukprn, command.UpdateLearnerRequest.Learner, earlierOnProgramme, laterOnProgramme, LearningType.Apprenticeship, command.CorrelationId, command.ReceivedOn, command.UpdateLearnerRequest.ConsumerReference, Guid.Empty, false))
            .Returns(evt);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert - only one LearnerDataEvent published for the whole group, built from the earliest item (the original apprenticeship)
        _approvedApprenticeshipExistsChecker.Verify(x =>
            x.Exists(command.Ukprn, command.UpdateLearnerRequest.Learner.Uln.ToString(), 1, new DateTime(2025, 9, 1)), Times.Once);
        _approvedApprenticeshipExistsChecker.VerifyNoOtherCalls();

        _messageSession.Verify(x => x.Publish(evt, It.IsAny<PublishOptions>()), Times.Once);
        _messageSession.Verify(x => x.Publish(It.IsAny<LearnerDataEvent>(), It.IsAny<PublishOptions>()), Times.Once);
    }

    [Test]
    public async Task Then_Returns_From_BreakInLearning_Do_Not_Result_In_A_LearnerDataEvent_When_Already_Approved()
    {
        // Arrange - two OnProgs with the same StandardCode and AgreementId - Apprenticeship plus BiL return,
        // where the original apprenticeship is already approved.
        var earlierOnProgramme = BuildOnProgramme(standardCode: 1, agreementId: "A1", startDate: new DateTime(2025, 9, 1));
        var laterOnProgramme = BuildOnProgramme(standardCode: 1, agreementId: "A1", startDate: new DateTime(2026, 1, 1));
        var command = BuildCommand(earlierOnProgramme, laterOnProgramme);
        MockLearningApiResponse();
        MockLearningPutRequestBuilder(command);

        _approvedApprenticeshipExistsChecker
            .Setup(x => x.Exists(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateTime>()))
            .ReturnsAsync(true);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert - neither the original nor the BiL return item results in a LearnerDataEvent
        _approvedApprenticeshipExistsChecker.Verify(x =>
            x.Exists(command.Ukprn, command.UpdateLearnerRequest.Learner.Uln.ToString(), 1, new DateTime(2025, 9, 1)), Times.Once);
        _approvedApprenticeshipExistsChecker.VerifyNoOtherCalls();

        _messageSession.VerifyNoOtherCalls();
        _courseService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_Checks_Approval_Separately_For_Different_Standard_And_Agreement_Combinations()
    {
        // Arrange
        var approvedOnProgramme = BuildOnProgramme(standardCode: 1, agreementId: "A1", startDate: new DateTime(2025, 9, 1));
        var newOnProgramme = BuildOnProgramme(standardCode: 2, agreementId: "A2", startDate: new DateTime(2026, 1, 1));
        var command = BuildCommand(approvedOnProgramme, newOnProgramme);
        MockLearningApiResponse();
        MockLearningPutRequestBuilder(command);

        _approvedApprenticeshipExistsChecker
            .Setup(x => x.Exists(command.Ukprn, command.UpdateLearnerRequest.Learner.Uln.ToString(), 1, new DateTime(2025, 9, 1)))
            .ReturnsAsync(true);
        _approvedApprenticeshipExistsChecker
            .Setup(x => x.Exists(command.Ukprn, command.UpdateLearnerRequest.Learner.Uln.ToString(), 2, new DateTime(2026, 1, 1)))
            .ReturnsAsync(false);

        _courseService.Setup(x => x.GetStandardDetailsById("2"))
            .ReturnsAsync(new StandardDetailResponse { ApprenticeshipType = "Apprenticeship" });

        var evt = _fixture.Create<LearnerDataEvent>();
        _learnerDataEventMapper
            .Setup(x => x.Build(command.Ukprn, command.UpdateLearnerRequest.Learner, newOnProgramme, newOnProgramme, LearningType.Apprenticeship, command.CorrelationId, command.ReceivedOn, command.UpdateLearnerRequest.ConsumerReference, null, false))
            .Returns(evt);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert - only the genuinely new (StandardCode, AgreementId) combination gets published
        _messageSession.Verify(x => x.Publish(evt, It.IsAny<PublishOptions>()), Times.Once);
        _courseService.Verify(x => x.GetStandardDetailsById("1"), Times.Never);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Then_The_LearnerDataEvent_Carries_The_LearningKey_And_Whether_The_Learner_Is_Paid_Through_Our_Calc(bool isPaidByDas)
    {
        // Arrange
        var onProgramme = BuildOnProgramme(standardCode: 1, agreementId: "A1", startDate: new DateTime(2025, 9, 1));
        var command = BuildCommand(onProgramme);
        var learningResponse = new UpdateLearnerApiPutResponse { LearningKey = Guid.NewGuid(), IsPaidByDas = isPaidByDas };
        MockLearningApiResponse(_learningApiClient, learningResponse, HttpStatusCode.OK);
        MockLearningPutRequestBuilder(command);

        _approvedApprenticeshipExistsChecker
            .Setup(x => x.Exists(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateTime>()))
            .ReturnsAsync(false);

        _courseService.Setup(x => x.GetStandardDetailsById("1"))
            .ReturnsAsync(new StandardDetailResponse { ApprenticeshipType = "Apprenticeship" });

        var evt = _fixture.Create<LearnerDataEvent>();
        _learnerDataEventMapper
            .Setup(x => x.Build(command.Ukprn, command.UpdateLearnerRequest.Learner, onProgramme, onProgramme, LearningType.Apprenticeship, command.CorrelationId, command.ReceivedOn, command.UpdateLearnerRequest.ConsumerReference, learningResponse.LearningKey, isPaidByDas))
            .Returns(evt);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _messageSession.Verify(x => x.Publish(evt, It.IsAny<PublishOptions>()), Times.Once);
    }

    [Test]
    public async Task Then_A_Subsequent_Apprenticeship_Is_Not_Sent_As_Paid_Through_Our_Calc()
    {
        // Arrange - the Learning PUT is for the first apprenticeship, which Learning says is paid by DAS
        var approvedOnProgramme = BuildOnProgramme(standardCode: 1, agreementId: "A1", startDate: new DateTime(2025, 9, 1));
        var newOnProgramme = BuildOnProgramme(standardCode: 2, agreementId: "A2", startDate: new DateTime(2026, 1, 1));
        var command = BuildCommand(approvedOnProgramme, newOnProgramme);
        MockLearningApiResponse(_learningApiClient, new UpdateLearnerApiPutResponse { LearningKey = Guid.NewGuid(), IsPaidByDas = true }, HttpStatusCode.OK);
        MockLearningPutRequestBuilder(command);

        _approvedApprenticeshipExistsChecker
            .Setup(x => x.Exists(command.Ukprn, command.UpdateLearnerRequest.Learner.Uln.ToString(), 1, new DateTime(2025, 9, 1)))
            .ReturnsAsync(true);
        _approvedApprenticeshipExistsChecker
            .Setup(x => x.Exists(command.Ukprn, command.UpdateLearnerRequest.Learner.Uln.ToString(), 2, new DateTime(2026, 1, 1)))
            .ReturnsAsync(false);

        _courseService.Setup(x => x.GetStandardDetailsById("2"))
            .ReturnsAsync(new StandardDetailResponse { ApprenticeshipType = "Apprenticeship" });

        var evt = _fixture.Create<LearnerDataEvent>();
        _learnerDataEventMapper
            .Setup(x => x.Build(command.Ukprn, command.UpdateLearnerRequest.Learner, newOnProgramme, newOnProgramme, LearningType.Apprenticeship, command.CorrelationId, command.ReceivedOn, command.UpdateLearnerRequest.ConsumerReference, null, false))
            .Returns(evt);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _messageSession.Verify(x => x.Publish(evt, It.IsAny<PublishOptions>()), Times.Once);
    }

    [Test]
    public async Task Then_The_LearnerDataEvent_Is_Built_With_The_Latest_OnProgramme_After_A_Break_In_Learning()
    {
        // Arrange - the BiL return item is the one that carries the withdrawal
        var earlierOnProgramme = BuildOnProgramme(standardCode: 1, agreementId: "A1", startDate: new DateTime(2025, 9, 1));
        var laterOnProgramme = BuildOnProgramme(standardCode: 1, agreementId: "A1", startDate: new DateTime(2026, 1, 1));
        laterOnProgramme.WithdrawalDate = new DateTime(2026, 3, 1);
        // supplied out of order to prove the latest is picked by start date
        var command = BuildCommand(laterOnProgramme, earlierOnProgramme);
        var learningResponse = new UpdateLearnerApiPutResponse { LearningKey = Guid.NewGuid(), IsPaidByDas = true };
        MockLearningApiResponse(_learningApiClient, learningResponse, HttpStatusCode.OK);
        MockLearningPutRequestBuilder(command);

        _approvedApprenticeshipExistsChecker
            .Setup(x => x.Exists(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateTime>()))
            .ReturnsAsync(false);

        _courseService.Setup(x => x.GetStandardDetailsById("1"))
            .ReturnsAsync(new StandardDetailResponse { ApprenticeshipType = "Apprenticeship" });

        var evt = _fixture.Create<LearnerDataEvent>();
        _learnerDataEventMapper
            .Setup(x => x.Build(command.Ukprn, command.UpdateLearnerRequest.Learner, earlierOnProgramme, laterOnProgramme, LearningType.Apprenticeship, command.CorrelationId, command.ReceivedOn, command.UpdateLearnerRequest.ConsumerReference, learningResponse.LearningKey, true))
            .Returns(evt);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _messageSession.Verify(x => x.Publish(evt, It.IsAny<PublishOptions>()), Times.Once);
    }

    [Test]
    public async Task Then_Further_Approval_Is_Resolved_For_The_Changes_Learning_Reported()
    {
        // Arrange
        var (command, learningResponse) = ArrangeStartDateChange();

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _furtherApprovalService.Verify(x => x.Resolve(command.Ukprn, command.UpdateLearnerRequest.Learner.Uln, learningResponse), Times.Once);
    }

    [Test]
    public async Task Then_Further_Approval_Is_Not_Resolved_If_No_Changes()
    {
        // Arrange
        var command = _fixture.Create<UpdateLearnerCommand>();
        MockLearningApiResponse(_learningApiClient, new UpdateLearnerApiPutResponse(), HttpStatusCode.OK);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _furtherApprovalService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_Further_Approval_Is_Not_Resolved_If_Only_Personal_Details_Changed()
    {
        // Arrange
        var (command, _) = ArrangeStartDateChange(changes: [UpdateLearnerApiPutResponse.LearningUpdateChanges.PersonalDetails]);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _furtherApprovalService.VerifyNoOtherCalls();
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Then_Earnings_Is_Updated_With_The_Resolved_Further_Approval(bool furtherApprovalRequired)
    {
        // Arrange
        var (command, learningResponse) = ArrangeStartDateChange();
        _furtherApprovalService
            .Setup(x => x.Resolve(command.Ukprn, command.UpdateLearnerRequest.Learner.Uln, learningResponse))
            .ReturnsAsync(furtherApprovalRequired);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        VerifyEarningsUpdated(command, learningResponse, furtherApprovalRequired);
    }

    [Test]
    public async Task Then_Further_Approval_Is_Resolved_Before_Earnings_Is_Updated()
    {
        // Arrange
        var (command, _) = ArrangeStartDateChange();
        var calls = new List<string>();

        _furtherApprovalService
            .Setup(x => x.Resolve(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<BaseLearnerApiPutResponse>()))
            .Callback(() => calls.Add("resolve"))
            .ReturnsAsync(false);
        _earningsApiClient
            .Setup(x => x.PutWithResponseCode<UpdateOnProgrammeRequest, UpdateOnProgrammeEarningsApiPutResponse>(It.IsAny<UpdateOnProgrammeApiPutRequest>()))
            .Callback(() => calls.Add("earnings"))
            .ReturnsAsync(new ApiResponse<UpdateOnProgrammeEarningsApiPutResponse>(new UpdateOnProgrammeEarningsApiPutResponse(), HttpStatusCode.OK, string.Empty));

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        calls.Should().Equal("resolve", "earnings");
    }

    [Test]
    public async Task Then_The_Exception_Is_Propagated_And_Earnings_Is_Untouched_If_Resolving_Further_Approval_Fails()
    {
        // Arrange
        var (command, learningResponse) = ArrangeStartDateChange();
        _furtherApprovalService
            .Setup(x => x.Resolve(command.Ukprn, command.UpdateLearnerRequest.Learner.Uln, learningResponse))
            .ThrowsAsync(new HttpRequestException("approvals is down"));

        // Act / Assert
        Assert.ThrowsAsync<HttpRequestException>(async () => await _sut.Handle(command, CancellationToken.None));
        _earningsApiClient.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Then_EnglishAndMaths_Is_Withdrawn_With_The_Apprenticeship_Before_Learning_Is_Updated()
    {
        // Arrange
        var withdrawalDate = new DateTime(2027, 2, 10);
        var (command, course) = BuildCommandWithApprenticeshipWithdrawal(withdrawalDate);
        MockLearningApiResponse();

        DateTime? withdrawalDateWhenLearningRequestBuilt = null;
        DateTime? completionDateWhenLearningRequestBuilt = null;
        _updateLearningPutRequestBuilder
            .Setup(x => x.Build(command.Ukprn, command.UpdateLearnerRequest, command.LearnerKey))
            .Callback(() =>
            {
                withdrawalDateWhenLearningRequestBuilt = course.WithdrawalDate;
                completionDateWhenLearningRequestBuilt = course.CompletionDate;
            })
            .ReturnsAsync(_fixture.Create<UpdateLearningApiPutRequest>());

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        withdrawalDateWhenLearningRequestBuilt.Should().Be(withdrawalDate);
        completionDateWhenLearningRequestBuilt.Should().BeNull();
    }

    [Test]
    public async Task Then_The_Cached_Learner_Keeps_The_EnglishAndMaths_Dates_Sent_By_SLD()
    {
        // Arrange
        var (command, course) = BuildCommandWithApprenticeshipWithdrawal(new DateTime(2027, 2, 10));
        var completionDate = course.CompletionDate;
        MockLearningApiResponse();
        MockLearningPutRequestBuilder(command);

        DateTime? cachedWithdrawalDate = DateTime.MinValue;
        DateTime? cachedCompletionDate = null;
        _distributedCache
            .Setup(x => x.StoreLearner(It.IsAny<UpdateLearnerRequest>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .Callback(() =>
            {
                cachedWithdrawalDate = course.WithdrawalDate;
                cachedCompletionDate = course.CompletionDate;
            })
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        cachedWithdrawalDate.Should().BeNull();
        cachedCompletionDate.Should().Be(completionDate);
    }

    private (UpdateLearnerCommand Command, MathsAndEnglish Course) BuildCommandWithApprenticeshipWithdrawal(DateTime withdrawalDate)
    {
        var onProgramme = BuildOnProgramme(91, "AGREEMENT", new DateTime(2026, 10, 1));
        onProgramme.WithdrawalDate = withdrawalDate;
        onProgramme.PauseDate = null;
        var command = BuildCommand(onProgramme);

        // An English course completed after the apprenticeship withdrawal
        var course = _fixture.Create<MathsAndEnglish>();
        course.StartDate = new DateTime(2026, 10, 1);
        course.EndDate = new DateTime(2027, 5, 15);
        course.CompletionDate = new DateTime(2027, 5, 15);
        course.WithdrawalDate = null;
        course.PauseDate = null;
        command.UpdateLearnerRequest.Delivery.EnglishAndMaths = [course];

        return (command, course);
    }

    private (UpdateLearnerCommand Command, UpdateLearnerApiPutResponse LearningResponse) ArrangeStartDateChange(
        UpdateLearnerApiPutResponse.LearningUpdateChanges[]? changes = null)
    {
        var command = _fixture.Create<UpdateLearnerCommand>();

        var learningResponse = _fixture.Create<UpdateLearnerApiPutResponse>();
        learningResponse.ChangeDetails =
        [
            new UpdateLearnerApiPutResponse.ChangeDetail
            {
                ChangeType = UpdateLearnerApiPutResponse.LearningUpdateChanges.StartDate,
                RequiresApproval = true
            }
        ];
        learningResponse.FurtherApprovalNeeded = true;
        learningResponse.Changes.Clear();
        learningResponse.Changes.AddRange(changes ??
        [
            UpdateLearnerApiPutResponse.LearningUpdateChanges.StartDate,
            UpdateLearnerApiPutResponse.LearningUpdateChanges.Prices
        ]);

        MockLearningApiResponse(_learningApiClient, learningResponse, HttpStatusCode.OK);
        var apiPutRequest = MockLearningPutRequestBuilder(command);

        _updateEarningsOnProgrammeRequestBuilder
            .Setup(x => x.Build(command.UpdateLearnerRequest, learningResponse, apiPutRequest.Data, It.IsAny<bool>()))
            .ReturnsAsync(_fixture.Create<UpdateOnProgrammeApiPutRequest>());

        _earningsApiClient
            .Setup(x => x.PutWithResponseCode<UpdateOnProgrammeRequest, UpdateOnProgrammeEarningsApiPutResponse>(It.IsAny<UpdateOnProgrammeApiPutRequest>()))
            .ReturnsAsync(new ApiResponse<UpdateOnProgrammeEarningsApiPutResponse>(new UpdateOnProgrammeEarningsApiPutResponse(), HttpStatusCode.OK, string.Empty));

        return (command, learningResponse);
    }

    private void VerifyEarningsUpdated(UpdateLearnerCommand command, UpdateLearnerApiPutResponse learningResponse, bool furtherApprovalRequired)
    {
        _updateEarningsOnProgrammeRequestBuilder.Verify(x => x.Build(command.UpdateLearnerRequest, learningResponse, It.IsAny<UpdateLearningRequestBody>(), furtherApprovalRequired), Times.Once);
        _earningsApiClient.Verify(x => x.PutWithResponseCode<UpdateOnProgrammeRequest, UpdateOnProgrammeEarningsApiPutResponse>(It.IsAny<UpdateOnProgrammeApiPutRequest>()), Times.Once);
    }

    private UpdateLearnerCommand BuildCommand(params OnProgrammeRequestDetails[] onProgramme)
    {
        var command = _fixture.Create<UpdateLearnerCommand>();
        command.UpdateLearnerRequest.Delivery.OnProgramme = onProgramme.ToList();
        return command;
    }

    private static OnProgrammeRequestDetails BuildOnProgramme(int standardCode, string agreementId, DateTime startDate)
    {
        var fixture = new Fixture();
        var onProgramme = fixture.Create<OnProgrammeRequestDetails>();
        onProgramme.StandardCode = standardCode;
        onProgramme.AgreementId = agreementId;
        onProgramme.StartDate = startDate;
        return onProgramme;
    }

    /// <returns>LearningKey</returns>
    protected Guid MockLearningApiResponse()
    {
        var responseBody = new UpdateLearnerApiPutResponse();
        var response = new ApiResponse<UpdateLearnerApiPutResponse>(responseBody, HttpStatusCode.OK, string.Empty);
        _learningApiClient.Setup(x =>
                x.PutWithResponseCode<UpdateLearningRequestBody, UpdateLearnerApiPutResponse>(It.IsAny<UpdateLearningApiPutRequest>()))
            .ReturnsAsync(response);

        return responseBody.LearningKey;
    }

    /// <returns>LearningKey</returns>
    protected Guid MockLearningApiResponse(
        Mock<ILearningApiClient<LearningApiConfiguration>> learningApiClient,
        UpdateLearnerApiPutResponse responseBody,
        HttpStatusCode statusCode,
        string errorContent = "")
    {
        var response = new ApiResponse<UpdateLearnerApiPutResponse>(
            responseBody,
            statusCode,
            errorContent);

        learningApiClient.Setup(x =>
            x.PutWithResponseCode<UpdateLearningRequestBody, UpdateLearnerApiPutResponse>(It.IsAny<UpdateLearningApiPutRequest>()))
        .ReturnsAsync(response);

        return responseBody.LearningKey;
    }

    protected UpdateLearningApiPutRequest MockLearningPutRequestBuilder(UpdateLearnerCommand command)
    {
        var fixture = new Fixture();
        var apiPutRequest = fixture.Create<UpdateLearningApiPutRequest>();
        _updateLearningPutRequestBuilder.Setup(x => x.Build(command.Ukprn, command.UpdateLearnerRequest, command.LearnerKey)).ReturnsAsync(apiPutRequest);
        return apiPutRequest;
    }
}