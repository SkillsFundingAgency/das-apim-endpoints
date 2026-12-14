using MediatR;
using Microsoft.Extensions.Logging;
using NServiceBus;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Common.Domain.Types;
using SFA.DAS.LearnerData.Configuration;
using SFA.DAS.LearnerData.Enums;
using SFA.DAS.LearnerData.Extensions;
using SFA.DAS.LearnerData.Requests.EarningsInner;
using SFA.DAS.LearnerData.Requests.LearningInner;
using SFA.DAS.LearnerData.Responses.EarningsInner;
using SFA.DAS.LearnerData.Responses.LearningInner;
using SFA.DAS.LearnerData.Services;
using SFA.DAS.LearnerData.Services.ShortCourses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.LearnerData.Application.UpdateLearner;

public class UpdateLearnerCommandHandler(
    ILogger<UpdateLearnerCommandHandler> logger,
    ILearningApiClient<LearningApiConfiguration> learningApiClient,
    IEarningsApiClient<EarningsApiConfiguration> earningsApiClient,
    IUpdateLearningPutRequestBuilder updateLearningPutRequestBuilder,
    IUpdateEarningsOnProgrammeRequestBuilder updateEarningsOnProgrammeRequestBuilder,
    IUpdateEarningsEnglishAndMathsRequestBuilder updateEarningsEnglishAndMathsRequestBuilder,
    IFurtherApprovalService furtherApprovalService,
    ILearnerDataCacheService learnerDataCacheService,
    IMessageSession messageSession,
    IApprovedApprenticeshipExistsChecker approvedApprenticeshipExistsChecker,
    ICourseService courseService,
    ILearnerDataEventMapper learnerDataEventMapper,
    FeatureFlags featureFlags)
    : IRequestHandler<UpdateLearnerCommand>
{
    public async Task Handle(UpdateLearnerCommand command, CancellationToken cancellationToken)
    {
        logger.LogInformation("Updating learner with key {LearnerKey}", command.LearnerKey);

        await learnerDataCacheService.StoreLearner(command.UpdateLearnerRequest, command.Ukprn, cancellationToken);

        command.UpdateLearnerRequest.Delivery.EnglishAndMaths.ApplyApprenticeshipWithdrawal(command.UpdateLearnerRequest.Delivery.OnProgramme);

        UpdateLearnerApiPutResponse? learningResult = null;

        logger.LogInformation("Feature toggle ApprenticeshipUpdateLearner is {ApprenticeshipUpdateLearner}", featureFlags.ApprenticeshipUpdateLearner);
        if (featureFlags.ApprenticeshipUpdateLearner)
        {
            var request = await updateLearningPutRequestBuilder.Build(command.Ukprn, command.UpdateLearnerRequest, command.LearnerKey);

            var learningResponse = await learningApiClient.PutWithResponseCode<UpdateLearningRequestBody, UpdateLearnerApiPutResponse>(request);

            if (!learningResponse.StatusCode.IsSuccessStatusCode())
            {
                logger.LogError("Failed to update learner with key {LearnerKey}. Status code: {StatusCode}",
                    command.LearnerKey, learningResponse.StatusCode);
                throw new Exception($"Failed to update learner with key {command.LearnerKey}. Status code: {learningResponse.StatusCode}.");
            }

            var learningApiPutResponse = learningResponse.Body;
            learningResult = learningApiPutResponse;

            logger.LogInformation("Learner with key {LearnerKey} updated successfully. Changes: {@Changes}",
                command.LearnerKey, string.Join(", ", learningApiPutResponse));

            if (learningApiPutResponse.Changes.Count == 0 || learningApiPutResponse.Changes.HasPersonalDetailsOnly())
            {
                logger.LogInformation("No changes requiring earnings update for learner {LearnerKey}", command.LearnerKey);
            }
            else
            {
                var furtherApprovalRequired = await furtherApprovalService.Resolve(command.Ukprn, command.UpdateLearnerRequest.Learner.Uln, learningApiPutResponse);

                var releaseOnProgramme = false;
                var englishAndMathsCourseKeys = new List<Guid>();
                var removedEnglishAndMathsCourseKeys = new List<Guid>();

                //Update Earnings
                if (learningApiPutResponse.Changes.HasOnProgrammeUpdate())
                {
                    logger.LogInformation("Updating Earnings with OnProgramme changes for learning {LearningKey}", learningApiPutResponse.LearningKey);
                    var earningsOnProgrammeApiRequest = await updateEarningsOnProgrammeRequestBuilder.Build(command.UpdateLearnerRequest, learningApiPutResponse, request.Data, furtherApprovalRequired);
                    var earningsOnProgrammeResponse = await earningsApiClient.PutWithResponseCode<UpdateOnProgrammeRequest, UpdateOnProgrammeEarningsApiPutResponse>(earningsOnProgrammeApiRequest);

                    if (earningsOnProgrammeResponse.Body.HasNewEarningsProfileVersionBeenGenerated)
                    {
                        releaseOnProgramme = true;
                    }
                }

                if (learningApiPutResponse.Changes.HasEnglishAndMathsUpdate())
                {
                    logger.LogInformation("Updating Earnings with English and Maths changes for learning {LearningKey}", learningApiPutResponse.LearningKey);
                    var englishAndMathsRequest = updateEarningsEnglishAndMathsRequestBuilder.Build(command, learningApiPutResponse, request);
                    var englishAndMathsResponse = await earningsApiClient.PutWithResponseCode<UpdateEnglishAndMathsRequest, UpdateEnglishAndMathsEarningsApiPutResponse>(englishAndMathsRequest);
                    englishAndMathsCourseKeys = englishAndMathsResponse.Body.GetUpdatedCourseKeys();
                    removedEnglishAndMathsCourseKeys = englishAndMathsResponse.Body.RemovedCourseKeys;
                }

                logger.LogInformation("Earnings updated for learning {LearningKey}", learningApiPutResponse.LearningKey);

                var releaseEnglishAndMaths = englishAndMathsCourseKeys.Count > 0;

                if (learningApiPutResponse.Changes.HasForceEarningsSync())
                {
                    // Release All
                    await ReleaseEarnings(command, learningApiPutResponse.LearningKey, ReleaseType.All, []);

                    // In addition, also perform a release of any removed E&M courses
                    if (removedEnglishAndMathsCourseKeys.Count > 0)
                    {
                        await ReleaseEarnings(command, learningApiPutResponse.LearningKey, ReleaseType.FunctionalSkill, removedEnglishAndMathsCourseKeys);
                    }
                }
                else if (releaseOnProgramme || releaseEnglishAndMaths)
                {
                    var releaseType = GetReleaseType(releaseOnProgramme, releaseEnglishAndMaths);
                    await ReleaseEarnings(command, learningApiPutResponse.LearningKey, releaseType, englishAndMathsCourseKeys);
                }

            }
        }

        await PublishLearnerDataEventsForUnapprovedApprenticeships(command, learningResult);
    }

    private async Task ReleaseEarnings(UpdateLearnerCommand command, Guid learningKey, ReleaseType releaseType, List<Guid> englishAndMathsCourseKeys)
    {
        var releaseEarningsRequest = new ReleaseEarningsApiPostRequest(learningKey,
            new ReleaseEarningsRequest
            {
                LearnerKey = command.LearnerKey,
                LearnerRef = command.UpdateLearnerRequest.Learner.LearnerRef,
                ReleaseType = releaseType,
                EnglishAndMathsCourseKeys = englishAndMathsCourseKeys
            });
        await earningsApiClient.Post(releaseEarningsRequest);

        logger.LogInformation("Release earnings to payments for learning {LearningKey} with ReleaseType {ReleaseType} and {CourseKeyCount} English and Maths course keys",
            learningKey, releaseType, englishAndMathsCourseKeys.Count);
    }

    private async Task PublishLearnerDataEventsForUnapprovedApprenticeships(UpdateLearnerCommand command, UpdateLearnerApiPutResponse? learningResult)
    {
        // Group because a return from a Break in Learning (identified by sharing the same course and agreement id
        // as an earlier OnProgramme item) is not a new apprenticeship, so we don't publish a LearnerDataEvent for it.
        var groups = command.UpdateLearnerRequest.Delivery.OnProgramme
            .GroupBy(x => (x.StandardCode, x.AgreementId));

        // The Learning PUT is only made for the first apprenticeship, so that's the only one we know the learning of.
        // Any other apprenticeship isn't the learner's first, so it isn't paid through our calc either.
        var firstApprenticeship = command.UpdateLearnerRequest.Delivery.OnProgramme.GetFirstApprenticeshipOnProgrammes().FirstOrDefault();

        foreach (var group in groups)
        {
            var (standardCode, agreementId) = group.Key;
            var orderedOnProgrammes = group.OrderBy(x => x.StartDate).ToList();
            var earliestOnProgramme = orderedOnProgrammes.First();
            var latestOnProgramme = orderedOnProgrammes.Last();

            var isFirstApprenticeship = firstApprenticeship != null
                && firstApprenticeship.StandardCode == standardCode
                && firstApprenticeship.AgreementId == agreementId;
            var learningForGroup = isFirstApprenticeship ? learningResult : null;

            var alreadyApproved = await approvedApprenticeshipExistsChecker.Exists(
                command.Ukprn,
                command.UpdateLearnerRequest.Learner.Uln.ToString(),
                standardCode,
                earliestOnProgramme.StartDate);

            if (alreadyApproved)
            {
                logger.LogInformation(
                    "Approved apprenticeship already exists for learner {LearnerKey}, standard {StandardCode}, agreement {AgreementId} - not publishing LearnerDataEvent",
                    command.LearnerKey, standardCode, agreementId);
                continue;
            }

            logger.LogTrace("Publishing LearnerDataEvent for learner {LearnerKey}, standard {StandardCode}", command.LearnerKey, standardCode);
            var learningType = await GetLearningType(standardCode);
            var evt = learnerDataEventMapper.Build(
                command.Ukprn,
                command.UpdateLearnerRequest.Learner,
                earliestOnProgramme,
                latestOnProgramme,
                learningType,
                command.CorrelationId,
                command.ReceivedOn,
                command.UpdateLearnerRequest.ConsumerReference,
                learningForGroup?.LearningKey,
                learningForGroup?.IsPaidByDas ?? false);
            await messageSession.Publish(evt);
        }
    }

    private static ReleaseType GetReleaseType(bool releaseOnProgramme, bool releaseEnglishAndMaths)
    {
        if (releaseOnProgramme && releaseEnglishAndMaths)
            return ReleaseType.All;

        return releaseOnProgramme ? ReleaseType.OnProgramme : ReleaseType.FunctionalSkill;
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