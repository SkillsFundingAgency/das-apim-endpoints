using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Refit;
using SFA.DAS.RoatpCourseManagement.InnerApi.Models.DeleteProviderCourseLocations;
using SFA.DAS.RoatpCourseManagement.InnerApi.Requests;

namespace SFA.DAS.RoatpCourseManagement.Infrastructure;

public interface IRoatpCMApiRestClient
{
    [Patch("/providers/{ukprn}/courses/{larsCode}")]
    [Headers("Content-Type: application/json-patch+json")]
    Task<HttpResponseMessage> PatchProviderCourse(
        int ukprn,
        string larsCode,
        [Body] List<PatchOperation> operations,
        [Header(Constants.UserIdHeader)] string userId,
        [Header(Constants.UserDisplayNameHeader)] string userDisplayName,
        CancellationToken cancellationToken);

    [Delete("/providers/{ukprn}/locations/cleanup")]
    Task<HttpResponseMessage> CleanUpProviderLocations(
        int ukprn,
        [Header(Constants.UserIdHeader)] string userId,
        [Header(Constants.UserDisplayNameHeader)] string userDisplayName,
        CancellationToken cancellationToken);

    [Delete("/providers/{ukprn}/locations/{id}")]
    Task<HttpResponseMessage> DeleteProviderLocation(
        int ukprn,
        Guid id,
        [Header(Constants.UserIdHeader)] string userId,
        [Header(Constants.UserDisplayNameHeader)] string userDisplayName,
        CancellationToken cancellationToken);

    [Delete("/providers/{ukprn}/courses/{larsCode}")]
    Task<HttpResponseMessage> DeleteProviderCourse(
        int ukprn,
        string larsCode,
        [Header(Constants.UserIdHeader)] string userId,
        [Header(Constants.UserDisplayNameHeader)] string userDisplayName,
        CancellationToken cancellationToken);

    [Delete("/providers/{ukprn}/courses/{larsCode}/locations")]
    Task<HttpResponseMessage> BulkDeleteProviderCourseLocations(
        int ukprn,
        string larsCode,
        [Query] DeleteProviderCourseLocationOption options,
        [Header(Constants.UserIdHeader)] string userId,
        [Header(Constants.UserDisplayNameHeader)] string userDisplayName,
        CancellationToken cancellationToken);

    [Delete("/providers/{ukprn}/courses/{larsCode}/locations/{id}")]
    Task<HttpResponseMessage> DeleteProviderCourseLocation(
        int ukprn,
        string larsCode,
        Guid id,
        [Header(Constants.UserIdHeader)] string userId,
        [Header(Constants.UserDisplayNameHeader)] string userDisplayName,
        CancellationToken cancellationToken);
}
