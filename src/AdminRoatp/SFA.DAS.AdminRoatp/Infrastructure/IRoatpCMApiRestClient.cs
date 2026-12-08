using Refit;

namespace SFA.DAS.AdminRoatp.Infrastructure;

public interface IRoatpCMApiRestClient
{
    [Delete("/providers/{ukprn}/allowed-courses/{larsCode}")]
    Task<ApiResponse<object>> DeleteProviderAllowedCourse(
        int ukprn,
        string larsCode,
        [Header(Constants.UserIdHeader)] string userId,
        [Header(Constants.UserDisplayNameHeader)] string userDisplayName,
        CancellationToken cancellationToken);
}
