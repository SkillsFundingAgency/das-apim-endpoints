using MediatR;
using Microsoft.Extensions.Logging;
using NServiceBus;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.LearnerData.Application.Requests.Earnings;
using SFA.DAS.LearnerData.Events;
using SFA.DAS.LearnerData.Requests;
using SFA.DAS.LearnerData.Requests.LearningInner;
using SFA.DAS.LearnerData.Responses.EarningsInner;
using SFA.DAS.LearnerData.Responses.LearningInner;
using SFA.DAS.LearnerData.Services;
using SFA.DAS.LearnerData.Services.ShortCourses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using System.Net;
using SFA.DAS.Common.Domain.Types;

namespace SFA.DAS.LearnerData.Application.CreateShortCourseLearning;

#pragma warning disable CS8618
public class CreateDraftShortCourseCommandHandler(
    ILogger<CreateDraftShortCourseCommandHandler> logger,
    ILearningApiClient<LearningApiConfiguration> learningApiClient,
    IEarningsApiClient<EarningsApiConfiguration> earningsApiClient,
    ICreateDraftShortCoursePostRequestBuilder createDraftShortCoursePostRequestBuilder,
    ICreateUnapprovedShortCourseLearningRequestBuilder createUnapprovedShortCourseLearningRequestBuilder,
    IUpdateShortCourseOnProgrammeEarningPutRequestBuilder updateShortCourseOnProgrammeEarningPutRequestBuilder,
    IMessageSession messageSession,
    ILearnerDataCacheService learnerDataCacheService
) : IRequestHandler<CreateDraftShortCourseCommand, CreateDraftShortCourseResult>
{
    private const long TemporaryUln = 9999999999;

    public async Task<CreateDraftShortCourseResult> Handle(CreateDraftShortCourseCommand command, CancellationToken cancellationToken)
    {
        if (command.ShortCourseRequest.Learner.Uln == TemporaryUln)
        {
            logger.LogInformation("Ignoring temporary ULN {TemporaryUln} learner detected for provider {Ukprn}", TemporaryUln, command.Ukprn);
            return new CreateDraftShortCourseResult();
        }

        logger.LogInformation("Creating draft short course for provider {ProviderUkprn}", command.Ukprn);

        await learnerDataCacheService.StoreLearner(command.ShortCourseRequest, command.Ukprn, cancellationToken);

        var requestData = await createDraftShortCoursePostRequestBuilder.Build(command.ShortCourseRequest, command.Ukprn, command.AcademicYear);

        var learningResponse = await learningApiClient.PostWithResponseCode<CreateDraftShortCoursePostResponse>(new CreateDraftShortCourseApiPostRequest(requestData));

        //Short-circuit where learning ignored the request due to temporary rules around unhandled scenarios
        if (learningResponse.StatusCode == HttpStatusCode.NoContent)
        {
            return new CreateDraftShortCourseResult();
        }

        var correlationId = Guid.NewGuid();

        foreach (var (onProg, requestOnProg, result) in command.ShortCourseRequest.Delivery.OnProgramme.Zip(requestData.OnProgramme, learningResponse.Body.Results))
        {
            if (result.IsIgnored)
            {
                logger.LogInformation("Ignoring OnProgramme item for CourseCode {CourseCode}", onProg.CourseCode);
                continue;
            }

            if (result.IsReinstated)
            {
                await HandleReinstatedLearning(command, requestOnProg, result);
                continue;
            }

            await HandleNewLearning(command, requestData, onProg, requestOnProg, result, correlationId);
        }

        foreach (var removedResult in learningResponse.Body.Results.Where(r => r.IsRemoved))
        {
            await HandleRemovedLearning(removedResult, command.ShortCourseRequest.Learner.LearnerRef);
        }

        return new CreateDraftShortCourseResult { CorrelationId = correlationId };
    }

    private async Task HandleRemovedLearning(CreateShortCoursePostResponse removedResult, string learnerRef)
    {
        logger.LogInformation("Removing omitted Learning {LearningKey} / {CourseCode} from Earnings",
            removedResult.LearningKey, removedResult.Episode!.CourseCode);

        var earningsRequest = new DeleteShortCourseEarningsRequest(removedResult.LearningKey, removedResult.Episode!.EpisodeKey, removedResult.LearnerKey, learnerRef);
        var earningsResponse = await earningsApiClient.DeleteWithResponseCode<DeleteShortCourseEarningsResponse>(earningsRequest, true);

        if (!earningsResponse.StatusCode.IsSuccessStatusCode())
        {
            logger.LogError("Failed to delete earnings for omitted Learning {LearningKey}. Status: {StatusCode}",
                removedResult.LearningKey, earningsResponse.StatusCode);
            throw new Exception($"Failed to delete earnings for omitted Learning {removedResult.LearningKey}. Status: {earningsResponse.StatusCode}.");
        }

        logger.LogInformation("Earnings removed for omitted Learning {LearningKey}", removedResult.LearningKey);
    }

    private async Task HandleReinstatedLearning(CreateDraftShortCourseCommand command, OnProgramme requestOnProg, CreateShortCoursePostResponse result)
    {
        var earningsOnProg = ResolveOnProgrammeFromLearningResponse(requestOnProg, result);
        var earningsPutBody = updateShortCourseOnProgrammeEarningPutRequestBuilder.Build(earningsOnProg, result.LearnerKey, command.ShortCourseRequest.Learner.LearnerRef);
        await earningsApiClient.PutWithResponseCode<UpdateShortCourseOnProgrammeRequestBody, UpdateShortCourseEarningPutResponse>(
            new UpdateShortCourseOnProgrammeEarningPutRequest(result.LearningKey, result.Episode!.EpisodeKey, earningsPutBody));
    }

    private async Task HandleNewLearning(
        CreateDraftShortCourseCommand command,
        CreateDraftShortCourseRequest requestData,
        ShortCourseOnProgramme onProg,
        OnProgramme requestOnProg,
        CreateShortCoursePostResponse result,
        Guid correlationId)
    {
        var earningsOnProg = ResolveOnProgrammeFromLearningResponse(requestOnProg, result);
        var earningsRequestData = createUnapprovedShortCourseLearningRequestBuilder.Build(command.ShortCourseRequest, onProg, result.LearningKey, result.Episode!.EpisodeKey, command.Ukprn, earningsOnProg);
        await earningsApiClient.Post(new SFA.DAS.LearnerData.Requests.EarningsInner.PostCreateUnapprovedShortCourseLearningRequest(earningsRequestData));

        await messageSession.Publish(MapToEvent(command.Ukprn, requestData, onProg, earningsOnProg, command.ShortCourseRequest.ConsumerReference, correlationId, result.LearningKey));
    }

    private static ResolvedOnProgramme ResolveOnProgrammeFromLearningResponse(OnProgramme requestOnProg, CreateShortCoursePostResponse result)
    {
        var episode = result.Episode!;

        return new ResolvedOnProgramme
        {
            CourseCode = episode.CourseCode,
            Ukprn = episode.Ukprn,
            StartDate = episode.StartDate,
            ExpectedEndDate = episode.PlannedEndDate,
            CompletionDate = episode.CompletionDate,
            WithdrawalDate = episode.WithdrawalDate,
            WithdrawalReasonCode = requestOnProg.WithdrawalReasonCode,
            Milestones = requestOnProg.Milestones,
            Price = requestOnProg.Price,
            LearningType = requestOnProg.LearningType
        };
    }

    private static LearnerDataEvent MapToEvent(
        long ukprn,
        CreateDraftShortCourseRequest request,
        ShortCourseOnProgramme onProg,
        ResolvedOnProgramme earningsOnProg,
        string consumerReference,
        Guid correlationId,
        Guid learningKey)
    {
        return new LearnerDataEvent
        {
            ULN = request.LearnerUpdateDetails.Uln,
            UKPRN = ukprn,
            FirstName = request.LearnerUpdateDetails.FirstName,
            LastName = request.LearnerUpdateDetails.LastName,
            Email = request.LearnerUpdateDetails.EmailAddress,
            DoB = request.LearnerUpdateDetails.DateOfBirth,
            StartDate = earningsOnProg.StartDate,
            PlannedEndDate = earningsOnProg.ExpectedEndDate,
            PercentageLearningToBeDelivered = 100,
            EpaoPrice = 0,
            TrainingPrice = (int)earningsOnProg.Price,
            IsFlexiJob = false,
            PlannedOTJTrainingHours = 0,
            AgreementId = onProg.AgreementId,
            StandardCode = 0,
            ConsumerReference = consumerReference,
            LarsCode = earningsOnProg.CourseCode,
            CorrelationId = correlationId,
            ReceivedDate = DateTime.UtcNow,
            LearningType = (LearningType)earningsOnProg.LearningType,
            LearningKey = learningKey,
            // short course earnings are always paid through our calc
            OnServicePayments = true
        };
    }
}
#pragma warning restore CS8618
