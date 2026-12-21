using RestEase;
using SFA.DAS.RoatpProviderModeration.Application.InnerApi.Requests;
using SFA.DAS.RoatpProviderModeration.Application.InnerApi.Responses;

namespace SFA.DAS.RoatpProviderModeration.Application.Infrastructure;

public interface IRoatpV2ApiClient : IHealthChecker
{
    [Get("Providers/{ukprn}")]
    [AllowAnyStatusCode]
    Task<Response<GetProviderResponse>> GetProvider([Path] int ukprn, CancellationToken cancellationToken);

    [Patch("Providers/{ukprn}")]
    [Header("Content-Type", "application/json-patch+json")]
    Task UpdateProviderDescription(
        [Path] int ukprn,
        [Body] List<PatchOperation> patchOperations,
        [Header(Constants.UserIdHeader)] string userId,
        [Header(Constants.UserDisplayNameHeader)] string userDisplayName,
        CancellationToken cancellationToken);
}