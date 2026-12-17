using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.LearnerData.Requests.EarningsInner;
using SFA.DAS.LearnerData.Requests.LearningInner;
using SFA.DAS.LearnerData.Responses.LearningInner;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.LearnerData.Application.SyncOptedOutProviders;

public class SyncOptedOutProvidersCommand : IRequest<List<long>>;

/// <summary>
/// FLP-2287 option 2 spike: brings stored earnings in line with the opt-in configuration, so the configuration doesn't have to be
/// kept stale to perform an opt-out. Earnings reports the providers that have earnings, are no longer in the configuration and have not
/// been completed. For each: the opt-out is recorded in Earnings (fixing the cut-off date from which earnings are removed), every learning
/// has its earnings from the cut-off removed, the provider's episodes in Learning are moved to SLD funding, and the opt-out is marked complete.
/// Safe to re-run: the cut-off is fixed by the first call, each Earnings step is idempotent, and a provider only drops off the list once it is
/// marked complete, which is last. A failure for one provider does not stop the others.
/// </summary>
public class SyncOptedOutProvidersCommandHandler(
    ILogger<SyncOptedOutProvidersCommandHandler> logger,
    ILearningApiClient<LearningApiConfiguration> learningApiClient,
    IEarningsApiClient<EarningsApiConfiguration> earningsApiClient
) : IRequestHandler<SyncOptedOutProvidersCommand, List<long>>
{
    public async Task<List<long>> Handle(SyncOptedOutProvidersCommand command, CancellationToken cancellationToken)
    {
        var ukprns = await earningsApiClient.Get<List<long>>(new GetOptedOutProvidersRequest())
                     ?? throw new Exception("Failed to get opted out providers. Earnings response was null.");

        logger.LogInformation("Syncing {Count} opted out providers", ukprns.Count);

        var synced = new List<long>();
        var failures = new List<Exception>();

        foreach (var ukprn in ukprns)
        {
            try
            {
                await OptOutProvider(ukprn);
                synced.Add(ukprn);
            }
            catch (Exception e)
            {
                logger.LogError(e, "Failed to opt out provider {Ukprn}", ukprn);
                failures.Add(e);
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException($"Failed to opt out {failures.Count} of {ukprns.Count} providers. Providers synced: {string.Join(", ", synced)}", failures);
        }

        return synced;
    }

    private async Task OptOutProvider(long ukprn)
    {
        logger.LogInformation("Opting out provider {Ukprn}", ukprn);

        var optOutResponse = await earningsApiClient.PostWithResponseCode<object>(new RecordProviderOptOutApiPostRequest(ukprn), false);

        if (!optOutResponse.StatusCode.IsSuccessStatusCode())
        {
            throw new Exception($"Failed to record opt out of provider {ukprn} in earnings. Status code: {optOutResponse.StatusCode}.");
        }

        var learnings = await learningApiClient.Get<List<LearningForOptOutResponse>>(new GetLearningsForOptOutRequest(ukprn))
                        ?? throw new Exception($"Failed to get learnings for provider {ukprn}. Learning response was null.");

        foreach (var learning in learnings)
        {
            var request = new OptOutLearningApiPostRequest(learning.LearningKey, new OptOutLearningRequest
            {
                Ukprn = ukprn,
                LearnerKey = learning.LearnerKey,
                LearnerRef = learning.LearnerRef ?? string.Empty
            });

            var response = await earningsApiClient.PostWithResponseCode<object>(request, false);

            if (!response.StatusCode.IsSuccessStatusCode())
            {
                throw new Exception($"Failed to opt out learning {learning.LearningKey} in earnings. Status code: {response.StatusCode}.");
            }
        }

        var learningResponse = await learningApiClient.PostWithResponseCode<object>(new OptOutProviderApiPostRequest(ukprn), false);

        if (!learningResponse.StatusCode.IsSuccessStatusCode())
        {
            throw new Exception($"Failed to opt out provider {ukprn} in learning. Status code: {learningResponse.StatusCode}.");
        }

        var completeResponse = await earningsApiClient.PostWithResponseCode<object>(new CompleteProviderOptOutApiPostRequest(ukprn), false);

        if (!completeResponse.StatusCode.IsSuccessStatusCode())
        {
            throw new Exception($"Failed to complete opt out of provider {ukprn} in earnings. Status code: {completeResponse.StatusCode}.");
        }

        logger.LogInformation("Provider {Ukprn} opted out: {Count} learnings processed in earnings and the opt-out completed", ukprn, learnings.Count);
    }
}
