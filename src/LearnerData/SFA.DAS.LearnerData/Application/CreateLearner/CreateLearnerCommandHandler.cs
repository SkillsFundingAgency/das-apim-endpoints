using System.Diagnostics.CodeAnalysis;
using MediatR;
using Microsoft.Extensions.Logging;
using NServiceBus;
using SFA.DAS.LearnerData.Requests;
using SFA.DAS.LearnerData.Requests.EarningsInner;
using SFA.DAS.LearnerData.Requests.LearningInner;
using SFA.DAS.LearnerData.Responses.LearningInner;
using SFA.DAS.LearnerData.Services;
using SFA.DAS.LearnerData.Services.ShortCourses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.LearnerData.Configuration;
using SFA.DAS.LearnerData.Enums;
using SFA.DAS.LearnerData.Extensions;
using SFA.DAS.Common.Domain.Types;

namespace SFA.DAS.LearnerData.Application.CreateLearner;

public class CreateLearnerCommandHandler(
    ILogger<CreateLearnerCommandHandler> logger,
    IMessageSession messageSession,
    ILearningApiClient<LearningApiConfiguration> learningApiClient,
    ICreateDraftLearningApiPostRequestBuilder createDraftLearningApiPostRequestBuilder,
    IEarningsApiClient<EarningsApiConfiguration> earningsApiClient,
    IUpdateEarningsOnProgrammeRequestBuilder updateEarningsOnProgrammeRequestBuilder,
    IUpdateEarningsEnglishAndMathsRequestBuilder updateEarningsEnglishAndMathsRequestBuilder,
    ICreateUnapprovedApprenticeshipLearningRequestBuilder createUnapprovedApprenticeshipLearningRequestBuilder,
    ICourseService courseService,
    IFurtherApprovalService furtherApprovalService,
    ILearnerDataEventMapper learnerDataEventMapper,
    ILearnerDataCacheService learnerDataCacheService,
    FeatureFlags featureFlags) : IRequestHandler<CreateLearnerCommand>
{
    public async Task Handle(CreateLearnerCommand command, CancellationToken cancellationToken)
    {
        logger.LogInformation("Handling CreateLearnerCommand for Ukprn {Ukprn}", command.Ukprn);

        await learnerDataCacheService.StoreLearner(command.Request, command.Ukprn, cancellationToken);

        command.Request.Delivery.EnglishAndMaths.ApplyApprenticeshipWithdrawal(command.Request.Delivery.OnProgramme.Cast<OnProgrammeRequestDetails>().ToList());

        var learningType = await GetLearningType(command.Request.Delivery.OnProgramme.MinBy(x => x.StartDate)!.StandardCode);

        CreateDraftLearnerApiPutResponse? learningResult = null;

        logger.LogInformation("Feature toggle ApprenticeshipCreateDraftLearner is {ApprenticeshipCreateDraftLearner}", featureFlags.ApprenticeshipCreateDraftLearner);
        if (featureFlags.ApprenticeshipCreateDraftLearner)
        {
            var postRequest = await createDraftLearningApiPostRequestBuilder.Build(command.Ukprn, command.Request, command.AcademicYear, learningType);

            var learningResponse = await learningApiClient.PostWithResponseCode<CreateDraftLearnerApiPutResponse>(postRequest);

            if (!learningResponse.StatusCode.IsSuccessStatusCode())
            {
                logger.LogError("Failed to create draft learner. Status code: {StatusCode}", learningResponse.StatusCode);
                throw new InvalidOperationException($"Failed to create draft learner. Status code: {learningResponse.StatusCode}.");
            }

            learningResult = learningResponse.Body;

            if (featureFlags.ApprenticeshipEarningsGeneration)
            {
                if (IsReinstatedApprovedLearner(learningResponse.Body))
                {
                    logger.LogInformation("Reinstating learner with learning key {LearningKey}", learningResponse.Body.LearningKey);
                    // a reinstated episode is still approved, so a change made by the reinstating POST (e.g. to the start date) can need further approval
                    var furtherApprovalRequired = await furtherApprovalService.Resolve(command.Ukprn, command.Request.Learner.Uln, learningResponse.Body);
                    var earningsOnProgrammeApiRequest = await updateEarningsOnProgrammeRequestBuilder.Build(learningResponse.Body.LearningKey, command.Request, learningResponse.Body, (UpdateLearningRequestBody)postRequest.Data, furtherApprovalRequired);
                    await earningsApiClient.Put(earningsOnProgrammeApiRequest);

                    // the reinstated learning's English and maths courses come back with it, so their earnings need recalculating too
                    if (learningResponse.Body.Changes.HasEnglishAndMathsUpdate())
                    {
                        logger.LogInformation("Updating Earnings with English and Maths changes for reinstated learning {LearningKey}", learningResponse.Body.LearningKey);
                        var englishAndMathsRequest = updateEarningsEnglishAndMathsRequestBuilder.Build(learningResponse.Body.LearningKey, command.Request, (UpdateLearningRequestBody)postRequest.Data);
                        await earningsApiClient.Put(englishAndMathsRequest);
                    }

                    if (learningResponse.Body.Changes.HasForceEarningsSync())
                    {
                        await ReleaseAllEarnings(command, learningResponse.Body);
                    }
                }
                else if (learningResponse.Body != null)
                {
                    logger.LogInformation("Creating draft learner with learning key {LearningKey}", learningResponse.Body.LearningKey);
                    var createUnapprovedApprenticeshipLearningRequest = await createUnapprovedApprenticeshipLearningRequestBuilder.Build(command.Ukprn, command.Request, learningResponse.Body, (UpdateLearningRequestBody)postRequest.Data);
                    var earningsResponse = await earningsApiClient.PostWithResponseCode<object>(createUnapprovedApprenticeshipLearningRequest);
                    if (!earningsResponse.StatusCode.IsSuccessStatusCode())
                    {
                        logger.LogError("Failed to create unapproved apprenticeship learning in earnings. Status code: {StatusCode}", earningsResponse.StatusCode);
                        throw new InvalidOperationException($"Failed to create unapproved apprenticeship learning in earnings. Status code: {earningsResponse.StatusCode}.");
                    }
                }

                if (learningResponse.Body?.RemovedLearningKey is { } removedLearningKey)
                {
                    logger.LogInformation("Deleting omitted course's draft earnings with learning key {RemovedLearningKey}", removedLearningKey);
                    var deleteLearningRequest = new DeleteLearningRequest(removedLearningKey);
                    var deleteResponse = await earningsApiClient.DeleteWithResponseCode<NullResponse>(deleteLearningRequest);
                    if (!deleteResponse.StatusCode.IsSuccessStatusCode())
                    {
                        logger.LogError("Failed to delete omitted course's draft earnings. Status code: {StatusCode}", deleteResponse.StatusCode);
                        throw new InvalidOperationException($"Failed to delete omitted course's draft earnings. Status code: {deleteResponse.StatusCode}.");
                    }
                }
            }
        }

        logger.LogTrace("Publishing LearnerDataEvent");
        var onProgramme = command.Request.Delivery.OnProgramme.MinBy(x => x.StartDate)!;
        // the same apprenticeship the Learning POST was made for, so the latest item carries any withdrawal or completion
        var latestOnProgramme = command.Request.Delivery.OnProgramme.Cast<OnProgrammeRequestDetails>().ToList()
            .GetFirstApprenticeshipOnProgrammes().Last();
        var evt = learnerDataEventMapper.Build(
            command.Ukprn,
            command.Request.Learner,
            onProgramme,
            latestOnProgramme,
            learningType,
            command.CorrelationId,
            command.ReceivedOn,
            command.Request.ConsumerReference,
            learningResult?.LearningKey,
            learningResult?.IsPaidByDas ?? false);
        await messageSession.Publish(evt);
    }

    private static bool IsReinstatedApprovedLearner([NotNullWhen(true)] CreateDraftLearnerApiPutResponse? learningResponse)
    {
        return learningResponse is { IsApproved: true, Changes: not null }
            && learningResponse.Changes.Contains(BaseLearnerApiPutResponse.LearningUpdateChanges.Reinstated);
    }

    private async Task ReleaseAllEarnings(CreateLearnerCommand command, CreateDraftLearnerApiPutResponse learningResponse)
    {
        var releaseEarningsRequest = new ReleaseEarningsApiPostRequest(learningResponse.LearningKey,
            new ReleaseEarningsRequest
            {
                LearnerKey = learningResponse.LearnerKey,
                LearnerRef = command.Request.Learner.LearnerRef,
                ReleaseType = ReleaseType.All
            });
        await earningsApiClient.Post(releaseEarningsRequest);

        logger.LogInformation("Release all earnings to payments for reinstated learning {LearningKey} as earnings sync is forced", learningResponse.LearningKey);
    }

    private async Task<LearningType> GetLearningType(int standardCode)
    {
        var standard = await courseService.GetStandardDetailsById(standardCode.ToString());

        if (standard == null)
        {
            throw new InvalidCourseException($"Courses API could not find standard {standardCode}.");
        }

        if (!Enum.TryParse<LearningType>(standard.ApprenticeshipType, out var learningType))
        {
            throw new InvalidOperationException($"Unrecognised apprenticeship type '{standard.ApprenticeshipType}' for standard {standardCode}.");
        }

        return learningType;
    }
}