using Microsoft.AspNetCore.JsonPatch;
using Refit;
using SFA.DAS.AdminRoatp.InnerApi.Requests;
using SFA.DAS.SharedOuterApi.Types.InnerApi.Requests.Roatp;

namespace SFA.DAS.AdminRoatp.Infrastructure;

public interface IRoatpServiceRestApiClient
{
    [Patch("/organisations/{ukprn}")]
    Task PatchOrganisation(
        int ukprn,
        [Header(Constants.RequestingUserIdHeader)] string userId,
        [Body] JsonPatchDocument<PatchOrganisationModel> patchDoc,
        CancellationToken cancellationToken);

    [Put("/organisations/{ukprn}/course-types")]
    Task<HttpResponseMessage> PutCourseTypes(
        int ukprn,
        [Body] UpdateCourseTypesModel command,
        CancellationToken cancellationToken);

    [Post("/organisations")]
    Task<HttpResponseMessage> PostOrganisation(
        [Body] PostOrganisationRequest request,
        CancellationToken cancellationToken);
}
