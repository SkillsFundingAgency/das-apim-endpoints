using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Approvals.Application.SelectMultiple.Commands;
using SFA.DAS.Approvals.Application.SelectMultiple.Queries;
using SFA.DAS.Approvals.InnerApi;
using SFA.DAS.Approvals.InnerApi.LearnerData;
using SFA.DAS.Approvals.InnerApi.Requests;
using SFA.DAS.Approvals.InnerApi.Responses;
using SFA.DAS.Approvals.Services;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Approvals.UnitTests.Application.SelectMultiple.Commands;

public class SelectMultipleAddDraftApprenticeshipsCommandHandlerTests
{
    [Test, MoqAutoData]
    public async Task Then_Throws_When_LearnerIds_Empty(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        command.LearnerIds = [];

        var act = () => handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("LearnerIds must not be empty*");
    }

    [Test, MoqAutoData]
    public async Task Then_Throws_When_ValidationErrors_Are_Returned(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        LearnerDataValidationError validationError,
        [Frozen] Mock<IMediator> mediator,
        [Frozen] Mock<IInternalApiClient<LearnerDataInnerApiConfiguration>> learnerDataClient,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        command.LearnerIds = [1];

        mediator
            .Setup(x => x.Send(
                It.IsAny<ValidateSelectMultipleLearnerRecordsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidateSelectMultipleLearnerRecordsQueryResult
            {
                ValidationErrors = [validationError]
            });

        var act = () => handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Validation Failed for AddDraftApprenticeshipsCommand");

        learnerDataClient.Verify(
            x => x.PostWithResponseCode<List<LearnerDataRecord>>(It.IsAny<IPostApiRequest>(), true),
            Times.Never);
    }

    [Test, MoqAutoData]
    public async Task Then_Throws_When_LearnerData_ErrorContent_Is_Set(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        [Frozen] Mock<IMediator> mediator,
        [Frozen] Mock<IInternalApiClient<LearnerDataInnerApiConfiguration>> learnerDataClient,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        command.LearnerIds = [1];
        SetupValidationSuccess(mediator);

        learnerDataClient
            .Setup(x => x.PostWithResponseCode<List<LearnerDataRecord>>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<List<LearnerDataRecord>>(
                null, HttpStatusCode.BadRequest, "learner missing"));

        var act = () => handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Getting Learner Data Failed, Status Code BadRequest Error : learner missing");
    }

    [Test, MoqAutoData]
    public async Task Then_Throws_When_LearnerData_Count_Does_Not_Match(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        [Frozen] Mock<IMediator> mediator,
        [Frozen] Mock<IInternalApiClient<LearnerDataInnerApiConfiguration>> learnerDataClient,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        var learner = Learner(1);
        command.LearnerIds = [learner.Id, learner.Id + 1];
        SetupValidationSuccess(mediator);

        learnerDataClient
            .Setup(x => x.PostWithResponseCode<List<LearnerDataRecord>>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<List<LearnerDataRecord>>(
                [learner], HttpStatusCode.OK, string.Empty));

        var act = () => handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Getting Learner Data Failed, expected 2 learners but received 1");
    }

    [Test, MoqAutoData]
    public async Task Then_Creates_Cohort_And_Posts_Mapped_Learners_When_All_Calls_Succeed(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        [Frozen] Mock<IMediator> mediator,
        [Frozen] Mock<IInternalApiClient<LearnerDataInnerApiConfiguration>> learnerDataClient,
        [Frozen] Mock<IReservationApiClient<ReservationApiConfiguration>> reservationApiClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> apiClient,
        [Frozen] Mock<IAddCourseTypeFromRulesService> courseTypeService,
        Guid reservationId,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        var learner = Learner(1);
        command.LearnerIds = [learner.Id, learner.Id]; // Handler should deduplicate IDs.
        command.CohortId = null;
        command.CohortReference = null;
        SetupValidationSuccess(mediator);

        learnerDataClient
            .Setup(x => x.PostWithResponseCode<List<LearnerDataRecord>>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<List<LearnerDataRecord>>(
                [learner], HttpStatusCode.OK, string.Empty));

        reservationApiClient
            .Setup(x => x.PostWithResponseCode<BulkCreateReservationsWithNonLevyResult>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<BulkCreateReservationsWithNonLevyResult>(
                new BulkCreateReservationsWithNonLevyResult
                {
                    BulkCreateResults =
                    [
                        new()
                        {
                            ULN = learner.Uln.ToString(),
                            ReservationId = reservationId
                        }
                    ]
                },
                HttpStatusCode.OK,
                string.Empty));

        var cohort = new CreateCohortResponse
        {
            CohortId = 123,
            CohortReference = "COHORT-123"
        };

        apiClient
            .Setup(x => x.PostWithResponseCode<CreateCohortResponse>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<CreateCohortResponse>(
                cohort, HttpStatusCode.OK, string.Empty));

        apiClient
            .Setup(x => x.PostWithResponseCode<GetBulkUploadAddDraftApprenticeshipsResponse>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<GetBulkUploadAddDraftApprenticeshipsResponse>(
                new GetBulkUploadAddDraftApprenticeshipsResponse(),
                HttpStatusCode.OK,
                string.Empty));

        var mappedLearners = new List<BulkUploadAddDraftApprenticeshipExtendedRequest>
        {
            new BulkUploadAddDraftApprenticeshipExtendedRequest()
            {
                Uln = learner.Uln.ToString(),
                FirstName = learner.FirstName,
                DateOfBirthAsString = "2000-01-02",
                CostAsString = "1500",
                CohortRef = cohort.CohortReference,
                ReservationId = reservationId,
                MinimumAgeAtApprenticeshipStart = 15,
                MaximumAgeAtApprenticeshipStart = 115
            }
        };
        courseTypeService
            .Setup(x => x.MapAndAddCourseTypeData(
                It.IsAny<List<BulkUploadAddDraftApprenticeshipRequest>>()))
            .ReturnsAsync(mappedLearners);

        var result = await handler.Handle(command, CancellationToken.None);

        result.CohortReference.Should().Be(cohort.CohortReference);

        courseTypeService.Verify(
            x => x.MapAndAddCourseTypeData(It.Is<List<BulkUploadAddDraftApprenticeshipRequest>>(
                records =>
                    records.Count == 1 &&
                    records[0].Uln == learner.Uln.ToString() &&
                    records[0].FirstName == learner.FirstName &&
                    records[0].DateOfBirthAsString == "2000-01-02" &&
                    records[0].CostAsString == "1500" &&
                    records[0].CohortRef == cohort.CohortReference &&
                    records[0].DeliveryModel == DeliveryModel.Regular &&
                    records[0].ReservationId == reservationId
                    )),
            Times.Once);

        apiClient.Verify(
            x => x.PostWithResponseCode<CreateCohortResponse>(It.IsAny<IPostApiRequest>(), true),
            Times.Once);

        apiClient.Verify(
            x => x.PostWithResponseCode<GetBulkUploadAddDraftApprenticeshipsResponse>(
                It.IsAny<IPostApiRequest>(), true),
            Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_Maps_FlexiJob_Learner_To_FlexiJobAgency_DeliveryModel(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        [Frozen] Mock<IMediator> mediator,
        [Frozen] Mock<IInternalApiClient<LearnerDataInnerApiConfiguration>> learnerDataClient,
        [Frozen] Mock<IReservationApiClient<ReservationApiConfiguration>> reservationApiClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> apiClient,
        [Frozen] Mock<IAddCourseTypeFromRulesService> courseTypeService,
        Guid reservationId,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        var learner = Learner(1);
        learner.IsFlexiJob = true;
        command.LearnerIds = [learner.Id];
        command.CohortId = null;
        command.CohortReference = null;
        SetupValidationSuccess(mediator);

        learnerDataClient
            .Setup(x => x.PostWithResponseCode<List<LearnerDataRecord>>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<List<LearnerDataRecord>>(
                [learner], HttpStatusCode.OK, string.Empty));

        reservationApiClient
            .Setup(x => x.PostWithResponseCode<BulkCreateReservationsWithNonLevyResult>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<BulkCreateReservationsWithNonLevyResult>(
                new BulkCreateReservationsWithNonLevyResult
                {
                    BulkCreateResults =
                    [
                        new()
                        {
                            ULN = learner.Uln.ToString(),
                            ReservationId = reservationId
                        }
                    ]
                },
                HttpStatusCode.OK,
                string.Empty));

        apiClient
            .Setup(x => x.PostWithResponseCode<CreateCohortResponse>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<CreateCohortResponse>(
                new CreateCohortResponse { CohortId = 123, CohortReference = "COHORT-123" },
                HttpStatusCode.OK,
                string.Empty));

        apiClient
            .Setup(x => x.PostWithResponseCode<GetBulkUploadAddDraftApprenticeshipsResponse>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<GetBulkUploadAddDraftApprenticeshipsResponse>(
                new GetBulkUploadAddDraftApprenticeshipsResponse(),
                HttpStatusCode.OK,
                string.Empty));

        courseTypeService
            .Setup(x => x.MapAndAddCourseTypeData(
                It.IsAny<List<BulkUploadAddDraftApprenticeshipRequest>>()))
            .ReturnsAsync((List<BulkUploadAddDraftApprenticeshipRequest> records) =>
                records.Select(x => new BulkUploadAddDraftApprenticeshipExtendedRequest
                {
                    Uln = x.Uln,
                    DeliveryModel = x.DeliveryModel
                }).ToList());

        await handler.Handle(command, CancellationToken.None);

        courseTypeService.Verify(
            x => x.MapAndAddCourseTypeData(It.Is<List<BulkUploadAddDraftApprenticeshipRequest>>(
                records => records.Single().DeliveryModel == DeliveryModel.FlexiJobAgency)),
            Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_Throws_When_CohortId_Is_Supplied_Without_CohortReference(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        [Frozen] Mock<IMediator> mediator,
        [Frozen] Mock<IReservationApiClient<ReservationApiConfiguration>> reservationApiClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> apiClient,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        command.LearnerIds = [1];
        command.CohortId = 123;
        command.CohortReference = null;

        var act = () => handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("CohortId and CohortReference must be supplied together*");

        VerifyNoSideEffects(mediator, reservationApiClient, apiClient);
    }

    [Test, MoqAutoData]
    public async Task Then_Throws_When_CohortReference_Is_Supplied_Without_CohortId(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        [Frozen] Mock<IMediator> mediator,
        [Frozen] Mock<IReservationApiClient<ReservationApiConfiguration>> reservationApiClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> apiClient,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        command.LearnerIds = [1];
        command.CohortId = null;
        command.CohortReference = "COHORT-123";

        var act = () => handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("CohortId and CohortReference must be supplied together*");

        VerifyNoSideEffects(mediator, reservationApiClient, apiClient);
    }

    [Test, MoqAutoData]
    public async Task Then_Throws_When_CohortId_Is_Supplied_With_Whitespace_CohortReference(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        [Frozen] Mock<IMediator> mediator,
        [Frozen] Mock<IReservationApiClient<ReservationApiConfiguration>> reservationApiClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> apiClient,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        command.LearnerIds = [1];
        command.CohortId = 123;
        command.CohortReference = "   ";

        var act = () => handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("CohortId and CohortReference must be supplied together*");

        VerifyNoSideEffects(mediator, reservationApiClient, apiClient);
    }

    [Test, MoqAutoData]
    public async Task Then_Uses_Existing_Cohort_And_Does_Not_Create_One_When_CohortId_And_CohortReference_Are_Supplied(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        [Frozen] Mock<IMediator> mediator,
        [Frozen] Mock<IInternalApiClient<LearnerDataInnerApiConfiguration>> learnerDataClient,
        [Frozen] Mock<IReservationApiClient<ReservationApiConfiguration>> reservationApiClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> apiClient,
        [Frozen] Mock<IAddCourseTypeFromRulesService> courseTypeService,
        Guid reservationId,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        var learner = Learner(1);
        command.LearnerIds = [learner.Id];
        command.CohortId = 456;
        command.CohortReference = "EXISTING-456";
        SetupSuccessfulCalls(mediator, learnerDataClient, reservationApiClient, apiClient, courseTypeService, learner, reservationId);

        var result = await handler.Handle(command, CancellationToken.None);

        result.CohortReference.Should().Be("EXISTING-456");

        apiClient.Verify(
            x => x.PostWithResponseCode<CreateCohortResponse>(It.IsAny<IPostApiRequest>(), true),
            Times.Never);

        apiClient.Verify(
            x => x.PostWithResponseCode<GetBulkUploadAddDraftApprenticeshipsResponse>(
                It.IsAny<IPostApiRequest>(), true),
            Times.Once);

        courseTypeService.Verify(
            x => x.MapAndAddCourseTypeData(It.Is<List<BulkUploadAddDraftApprenticeshipRequest>>(
                records =>
                    records.Count == 1 &&
                    records[0].CohortId == 456 &&
                    records[0].CohortRef == "EXISTING-456")),
            Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_Passes_Existing_Cohort_Details_To_Validation(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        [Frozen] Mock<IMediator> mediator,
        [Frozen] Mock<IInternalApiClient<LearnerDataInnerApiConfiguration>> learnerDataClient,
        [Frozen] Mock<IReservationApiClient<ReservationApiConfiguration>> reservationApiClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> apiClient,
        [Frozen] Mock<IAddCourseTypeFromRulesService> courseTypeService,
        Guid reservationId,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        var learner = Learner(1);
        command.LearnerIds = [learner.Id];
        command.CohortId = 456;
        command.CohortReference = "EXISTING-456";
        SetupSuccessfulCalls(mediator, learnerDataClient, reservationApiClient, apiClient, courseTypeService, learner, reservationId);

        await handler.Handle(command, CancellationToken.None);

        mediator.Verify(
            x => x.Send(
                It.Is<ValidateSelectMultipleLearnerRecordsQuery>(q =>
                    q.CohortId == 456 &&
                    q.CohortReference == "EXISTING-456" &&
                    q.TransferSenderAccountId == command.TransferSenderAccountId &&
                    q.EncodedPledgeApplicationId == command.EncodedPledgeApplicationId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_Creates_Cohort_When_No_Existing_Cohort_Details_Are_Supplied(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        [Frozen] Mock<IMediator> mediator,
        [Frozen] Mock<IInternalApiClient<LearnerDataInnerApiConfiguration>> learnerDataClient,
        [Frozen] Mock<IReservationApiClient<ReservationApiConfiguration>> reservationApiClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> apiClient,
        [Frozen] Mock<IAddCourseTypeFromRulesService> courseTypeService,
        Guid reservationId,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        var learner = Learner(1);
        command.LearnerIds = [learner.Id];
        command.CohortId = null;
        command.CohortReference = null;
        SetupSuccessfulCalls(mediator, learnerDataClient, reservationApiClient, apiClient, courseTypeService, learner, reservationId);

        var result = await handler.Handle(command, CancellationToken.None);

        result.CohortReference.Should().Be("COHORT-123");

        apiClient.Verify(
            x => x.PostWithResponseCode<CreateCohortResponse>(It.IsAny<IPostApiRequest>(), true),
            Times.Once);

        courseTypeService.Verify(
            x => x.MapAndAddCourseTypeData(It.Is<List<BulkUploadAddDraftApprenticeshipRequest>>(
                records =>
                    records.Count == 1 &&
                    records[0].CohortId == 123 &&
                    records[0].CohortRef == "COHORT-123")),
            Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_Maps_TransferSenderAccountId_To_Reservation_And_Draft_Apprenticeship_Requests(
        SelectMultipleAddDraftApprenticeshipsCommand command,
        [Frozen] Mock<IMediator> mediator,
        [Frozen] Mock<IInternalApiClient<LearnerDataInnerApiConfiguration>> learnerDataClient,
        [Frozen] Mock<IReservationApiClient<ReservationApiConfiguration>> reservationApiClient,
        [Frozen] Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> apiClient,
        [Frozen] Mock<IAddCourseTypeFromRulesService> courseTypeService,
        Guid reservationId,
        SelectMultipleAddDraftApprenticeshipsCommandHandler handler)
    {
        var learner = Learner(1);
        command.LearnerIds = [learner.Id];
        command.CohortId = 456;
        command.CohortReference = "EXISTING-456";
        command.TransferSenderAccountId = 789;
        SetupSuccessfulCalls(mediator, learnerDataClient, reservationApiClient, apiClient, courseTypeService, learner, reservationId);

        await handler.Handle(command, CancellationToken.None);

        reservationApiClient.Verify(
            x => x.PostWithResponseCode<BulkCreateReservationsWithNonLevyResult>(
                It.Is<PostBulkCreateReservationRequest>(r =>
                    ((BulkCreateReservationsRequest)r.Data).Reservations.Count == 1 &&
                    ((BulkCreateReservationsRequest)r.Data).Reservations[0].TransferSenderAccountId == 789),
                true),
            Times.Once);

        courseTypeService.Verify(
            x => x.MapAndAddCourseTypeData(It.Is<List<BulkUploadAddDraftApprenticeshipRequest>>(
                records => records.Count == 1 && records[0].TransferSenderId == 789)),
            Times.Once);
    }

    private static void VerifyNoSideEffects(
        Mock<IMediator> mediator,
        Mock<IReservationApiClient<ReservationApiConfiguration>> reservationApiClient,
        Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> apiClient)
    {
        mediator.Verify(
            x => x.Send(It.IsAny<ValidateSelectMultipleLearnerRecordsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);

        reservationApiClient.Verify(
            x => x.PostWithResponseCode<BulkCreateReservationsWithNonLevyResult>(It.IsAny<IPostApiRequest>(), true),
            Times.Never);

        apiClient.Verify(
            x => x.PostWithResponseCode<CreateCohortResponse>(It.IsAny<IPostApiRequest>(), true),
            Times.Never);
    }

    private static void SetupSuccessfulCalls(
        Mock<IMediator> mediator,
        Mock<IInternalApiClient<LearnerDataInnerApiConfiguration>> learnerDataClient,
        Mock<IReservationApiClient<ReservationApiConfiguration>> reservationApiClient,
        Mock<ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration>> apiClient,
        Mock<IAddCourseTypeFromRulesService> courseTypeService,
        LearnerDataRecord learner,
        Guid reservationId)
    {
        SetupValidationSuccess(mediator);

        learnerDataClient
            .Setup(x => x.PostWithResponseCode<List<LearnerDataRecord>>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<List<LearnerDataRecord>>(
                [learner], HttpStatusCode.OK, string.Empty));

        reservationApiClient
            .Setup(x => x.PostWithResponseCode<BulkCreateReservationsWithNonLevyResult>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<BulkCreateReservationsWithNonLevyResult>(
                new BulkCreateReservationsWithNonLevyResult
                {
                    BulkCreateResults =
                    [
                        new()
                        {
                            ULN = learner.Uln.ToString(),
                            ReservationId = reservationId
                        }
                    ]
                },
                HttpStatusCode.OK,
                string.Empty));

        apiClient
            .Setup(x => x.PostWithResponseCode<CreateCohortResponse>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<CreateCohortResponse>(
                new CreateCohortResponse { CohortId = 123, CohortReference = "COHORT-123" },
                HttpStatusCode.OK,
                string.Empty));

        apiClient
            .Setup(x => x.PostWithResponseCode<GetBulkUploadAddDraftApprenticeshipsResponse>(
                It.IsAny<IPostApiRequest>(), true))
            .ReturnsAsync(new ApiResponse<GetBulkUploadAddDraftApprenticeshipsResponse>(
                new GetBulkUploadAddDraftApprenticeshipsResponse(),
                HttpStatusCode.OK,
                string.Empty));

        courseTypeService
            .Setup(x => x.MapAndAddCourseTypeData(
                It.IsAny<List<BulkUploadAddDraftApprenticeshipRequest>>()))
            .ReturnsAsync((List<BulkUploadAddDraftApprenticeshipRequest> records) =>
                records.Select(x => new BulkUploadAddDraftApprenticeshipExtendedRequest
                {
                    Uln = x.Uln
                }).ToList());
    }

    private static void SetupValidationSuccess(Mock<IMediator> mediator)
    {
        mediator
            .Setup(x => x.Send(
                It.IsAny<ValidateSelectMultipleLearnerRecordsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidateSelectMultipleLearnerRecordsQueryResult
            {
                ValidationErrors = []
            });
    }

    private static LearnerDataRecord Learner(long id) => new()
    {
        Id = id,
        Uln = 1000000000 + id,
        FirstName = "Ada",
        LastName = "Lovelace",
        Email = "ada@example.com",
        Dob = new DateTime(2000, 1, 2),
        StartDate = new DateTime(2024, 9, 1),
        PlannedEndDate = new DateTime(2026, 8, 31),
        TrainingCode = "123",
        TrainingPrice = 1000,
        EpaoPrice = 500
    };
}