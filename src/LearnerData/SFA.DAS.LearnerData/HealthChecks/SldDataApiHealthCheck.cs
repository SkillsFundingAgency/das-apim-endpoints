using System.Diagnostics;
using System.Net;
using System.Security.Authentication;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using SFA.DAS.Api.Common.Infrastructure;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.LearnerData.Configuration;
using SFA.DAS.LearnerData.Requests.SldDataApi;
using SFA.DAS.LearnerData.Services;

namespace SFA.DAS.LearnerData.HealthChecks;

public class SldDataApiHealthCheck(
    ISldDataApiClient<SLDDataApiConfiguration> sldDataApiClient,
    ILogger<SldDataApiHealthCheck> logger)
    : IHealthCheck
{
    public static readonly string HealthCheckDescription = "SLD Data API";
    public static string HealthCheckResultDescription => $"{HealthCheckDescription} check";

    private const string AimReference = "60346498";
    private static readonly DateOnly StartDate = new(2025, 5, 1);

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var timer = Stopwatch.StartNew();
        ApiResponse<decimal?> response;
        try
        {
            response = await sldDataApiClient.GetWithResponseCode<decimal?>(new GetEnglishAndMathsValueRequest(AimReference, StartDate));
        }
        catch (Exception exception)
        {
            timer.Stop();
            logger.LogWarning(exception, "SLD Data API health check: the call to SLD failed");
            return HealthCheckResult.Unhealthy(DescribeFailure(exception), exception, DurationData(timer));
        }
        timer.Stop();

        if (response.StatusCode != HttpStatusCode.OK || response.Body == null)
        {
            logger.LogWarning("SLD Data API health check: status {StatusCode} and no English and maths value. Response: {ErrorContent}",
                (int)response.StatusCode, response.ErrorContent);
            return HealthCheckResult.Unhealthy($"SLD returned status {(int)response.StatusCode}", data: DurationData(timer));
        }

        return HealthCheckResult.Healthy(HealthCheckResultDescription, DurationData(timer));
    }

    private static string DescribeFailure(Exception exception) => exception switch
    {
        HttpRequestException { InnerException: AuthenticationException } => "SLD's certificate did not match a configured thumbprint",
        HttpRequestException => "Could not reach SLD",
        UnauthorizedAccessException => "Could not get a token for SLD",
        TaskCanceledException => "Timeout waiting for SLD",
        _ => $"SLD check failed: {exception.GetType().Name}"
    };

    private static Dictionary<string, object> DurationData(Stopwatch timer) =>
        new() { { "Duration", timer.Elapsed.ToHumanReadableString() } };
}
