using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using NUnit.Framework;
using Refit;
using SFA.DAS.RoatpCourseManagement.Infrastructure;
using SFA.DAS.RoatpCourseManagement.InnerApi.Models.DeleteProviderCourseLocations;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.RoatpCourseManagement.UnitTests.Infrastructure;

[TestFixture]
public class IRoatpCMApiRestClientTests
{
    [Test, MoqAutoData]
    public async Task WhenBulkDeletingProviderCourseLocations_ThenInvokesApiClient(int ukprn, string larsCode, string userId, string userDisplayName)
    {
        string url = $"/providers/{ukprn}/courses/{larsCode}/locations";
        StubHttpMessageHandler handler = new();
        using HttpClient httpClient = new(handler)
        {
            BaseAddress = new System.Uri("https://localhost/")
        };
        IRoatpCMApiRestClient client = RestService.For<IRoatpCMApiRestClient>(httpClient);

        await client.BulkDeleteProviderCourseLocations(
            ukprn,
            larsCode,
            DeleteProviderCourseLocationOption.DeleteEmployerLocations,
            userId,
            userDisplayName,
            CancellationToken.None);

        using (new AssertionScope())
        {
            handler.Request.Method.Should().Be(HttpMethod.Delete);
            handler.Request.RequestUri.AbsolutePath.Should().Be(url);
            handler.Request.RequestUri.Query.Should().Be("?options=DeleteEmployerLocations");
            handler.Request.Headers.GetValues(Constants.UserIdHeader).Should().ContainSingle().Which.Should().Be(userId);
            handler.Request.Headers.GetValues(Constants.UserDisplayNameHeader).Should().ContainSingle().Which.Should().Be(userDisplayName);
        }
    }

    [Test, MoqAutoData]
    public async Task WhenCleaningUpProviderLocations_ThenInvokesApiClient(int ukprn, string userId, string userDisplayName)
    {
        string url = $"/providers/{ukprn}/locations/cleanup";
        StubHttpMessageHandler handler = new();
        using HttpClient httpClient = new(handler)
        {
            BaseAddress = new System.Uri("https://localhost/")
        };
        IRoatpCMApiRestClient client = RestService.For<IRoatpCMApiRestClient>(httpClient);

        await client.CleanUpProviderLocations(
            ukprn,
            userId,
            userDisplayName,
            CancellationToken.None);

        using (new AssertionScope())
        {
            handler.Request.Method.Should().Be(HttpMethod.Delete);
            handler.Request.RequestUri.AbsolutePath.Should().Be(url);
            handler.Request.RequestUri.Query.Should().BeEmpty();
            handler.Request.Headers.GetValues(Constants.UserIdHeader).Should().ContainSingle().Which.Should().Be(userId);
            handler.Request.Headers.GetValues(Constants.UserDisplayNameHeader).Should().ContainSingle().Which.Should().Be(userDisplayName);
        }
    }

    [Test, MoqAutoData]
    public async Task WhenDeletingProviderCourse_ThenInvokesApiClient(int ukprn, string larsCode, string userId, string userDisplayName)
    {
        string url = $"/providers/{ukprn}/courses/{larsCode}";
        StubHttpMessageHandler handler = new();
        using HttpClient httpClient = new(handler)
        {
            BaseAddress = new System.Uri("https://localhost/")
        };
        IRoatpCMApiRestClient client = RestService.For<IRoatpCMApiRestClient>(httpClient);

        await client.DeleteProviderCourse(
            ukprn,
            larsCode,
            userId,
            userDisplayName,
            CancellationToken.None);

        using (new AssertionScope())
        {
            handler.Request.Method.Should().Be(HttpMethod.Delete);
            handler.Request.RequestUri.AbsolutePath.Should().Be(url);
            handler.Request.RequestUri.Query.Should().BeEmpty();
            handler.Request.Headers.GetValues(Constants.UserIdHeader).Should().ContainSingle().Which.Should().Be(userId);
            handler.Request.Headers.GetValues(Constants.UserDisplayNameHeader).Should().ContainSingle().Which.Should().Be(userDisplayName);
        }
    }

    [Test, MoqAutoData]
    public async Task WhenDeletingProviderLocation_ThenInvokesApiClient(int ukprn, Guid id, string userId, string userDisplayName)
    {
        string url = $"/providers/{ukprn}/locations/{id}";
        StubHttpMessageHandler handler = new();
        using HttpClient httpClient = new(handler)
        {
            BaseAddress = new System.Uri("https://localhost/")
        };
        IRoatpCMApiRestClient client = RestService.For<IRoatpCMApiRestClient>(httpClient);

        await client.DeleteProviderLocation(
            ukprn,
            id,
            userId,
            userDisplayName,
            CancellationToken.None);

        using (new AssertionScope())
        {
            handler.Request.Method.Should().Be(HttpMethod.Delete);
            handler.Request.RequestUri.AbsolutePath.Should().Be(url);
            handler.Request.RequestUri.Query.Should().BeEmpty();
            handler.Request.Headers.GetValues(Constants.UserIdHeader).Should().ContainSingle().Which.Should().Be(userId);
            handler.Request.Headers.GetValues(Constants.UserDisplayNameHeader).Should().ContainSingle().Which.Should().Be(userDisplayName);
        }
    }

    [Test, MoqAutoData]
    public async Task WhenDeletingProviderCourseLocation_ThenInvokesApiClient(int ukprn, string larsCode, Guid id, string userId, string userDisplayName)
    {
        string url = $"/providers/{ukprn}/courses/{larsCode}/locations/{id}";
        StubHttpMessageHandler handler = new();
        using HttpClient httpClient = new(handler)
        {
            BaseAddress = new System.Uri("https://localhost/")
        };
        IRoatpCMApiRestClient client = RestService.For<IRoatpCMApiRestClient>(httpClient);

        await client.DeleteProviderCourseLocation(ukprn, larsCode, id, userId, userDisplayName, CancellationToken.None);

        using (new AssertionScope())
        {
            handler.Request.Method.Should().Be(HttpMethod.Delete);
            handler.Request.RequestUri.AbsolutePath.Should().Be(url);
            handler.Request.RequestUri.Query.Should().BeEmpty();
            handler.Request.Headers.GetValues(Constants.UserIdHeader).Should().ContainSingle().Which.Should().Be(userId);
            handler.Request.Headers.GetValues(Constants.UserDisplayNameHeader).Should().ContainSingle().Which.Should().Be(userDisplayName);
        }
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        public HttpRequestMessage Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)
            {
                RequestMessage = request
            });
        }
    }
}
