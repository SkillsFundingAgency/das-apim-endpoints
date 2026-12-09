using System.Net;
using MediatR;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.FindApprenticeshipJobs.InnerApi.Requests;
using SFA.DAS.FindApprenticeshipJobs.InnerApi.Responses;
using SFA.DAS.FindApprenticeshipJobs.Interfaces;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Apim.Shared.Models;

namespace SFA.DAS.FindApprenticeshipJobs.Application.Queries;

public class GetLiveVacancyQueryHandler(IRecruitApiClient<RecruitApiV2Configuration> recruitApiClient,
    ILiveVacancyMapper liveVacancyMapper,
    ICourseService courseService,
    ILogger<GetLiveVacancyQueryHandler> logger)
    : IRequestHandler<GetLiveVacancyQuery, GetLiveVacancyQueryResult>
{
    public async Task<GetLiveVacancyQueryResult> Handle(GetLiveVacancyQuery request, CancellationToken cancellationToken)
    {
        var liveVacancyNotFoundPolicy = GetLiveVacancyNotFoundPolicy(request);

        var vacancyApiResponse = await liveVacancyNotFoundPolicy.ExecuteAsync(_ => recruitApiClient.GetWithResponseCode<GetLiveVacancyApiResponse>(
                    new GetLiveVacancyApiRequest(request.VacancyReference)), cancellationToken); 

        if (vacancyApiResponse.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogWarning("GetLiveVacancyQueryHandler: Vacancy {VacancyReference} not found after all retries",
                request.VacancyReference);
            return new GetLiveVacancyQueryResult();
        }

        if (!vacancyApiResponse.StatusCode.IsSuccessStatusCode())
        {
            logger.LogError(
                "GetLiveVacancyQueryHandler: Unexpected response {StatusCode} for vacancy {VacancyReference}",
                vacancyApiResponse.StatusCode,
                request.VacancyReference);
            throw new InvalidOperationException(
                $"Unexpected status code {vacancyApiResponse.StatusCode} retrieving vacancy {request.VacancyReference}");
        }

        var standardsTask = courseService.GetActiveStandards<GetStandardsListResponse>(
            nameof(GetStandardsListResponse));

        var standards = await standardsTask;

        var result = liveVacancyMapper.Map(vacancyApiResponse.Body, standards);

        return new GetLiveVacancyQueryResult { LiveVacancy = result };
    }

    private AsyncRetryPolicy<ApiResponse<GetLiveVacancyApiResponse>> GetLiveVacancyNotFoundPolicy(GetLiveVacancyQuery request)
    {
        const int maxRetries = 3;
        const int baseDelaySeconds = 2;

        return Policy
            .HandleResult<ApiResponse<GetLiveVacancyApiResponse>>(
                r => r.StatusCode == HttpStatusCode.NotFound)
            .WaitAndRetryAsync(
                retryCount: maxRetries,
                sleepDurationProvider: attempt =>
                    TimeSpan.FromSeconds(baseDelaySeconds * Math.Pow(2, attempt - 1)), // 2s, 4s, 8s
                onRetry: (_, timespan, retryCount, _) =>
                {
                    logger.LogInformation(
                        "GetLiveVacancyQueryHandler: Vacancy {VacancyReference} not found — retry {RetryCount}/{MaxRetries} in {Delay}s.",
                        request.VacancyReference,
                        retryCount,
                        maxRetries,
                        timespan.TotalSeconds);
                });
    }
}