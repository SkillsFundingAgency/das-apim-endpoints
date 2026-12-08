using System.Threading;
using System.Threading.Tasks;
using Refit;
using SFA.DAS.RoatpCourseManagement.InnerApi.Models.DeleteProviderCourseLocations;

namespace SFA.DAS.RoatpCourseManagement.Infrastructure;

public interface IRoatpCMApiRestClient
{
    [Delete("/providers/{ukprn}/courses/{larsCode}/locations")]
    Task<ApiResponse<object>> BulkDeleteProviderCourseLocations(
        int ukprn,
        string larsCode,
        [Query] DeleteProviderCourseLocationOption options,
        [Header(Constants.UserIdHeader)] string userId,
        [Header(Constants.UserDisplayNameHeader)] string userDisplayName,
        CancellationToken cancellationToken);
}
