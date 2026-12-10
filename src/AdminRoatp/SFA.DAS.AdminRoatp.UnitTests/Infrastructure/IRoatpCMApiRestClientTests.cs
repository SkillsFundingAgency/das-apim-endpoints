using System.Net;
using FluentAssertions;
using FluentAssertions.Execution;
using Refit;
using SFA.DAS.AdminRoatp.Infrastructure;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.AdminRoatp.UnitTests.Infrastructure;

public class IRoatpCMApiRestClientTests
{
    [Test, MoqAutoData]
    public async Task WhenDeletingProviderAllowedCourse_ThenSendsUserDetailsAsHeaders(int ukprn, string larsCode, string userId, string userDisplayName)
    {
        string url = $"/providers/{ukprn}/allowed-courses/{larsCode}";
        StubHttpMessageHandler handler = new();
        using HttpClient httpClient = new(handler)
        {
            BaseAddress = new Uri("https://localhost/")
        };
        IRoatpCMApiRestClient client = RestService.For<IRoatpCMApiRestClient>(httpClient);

        await client.DeleteProviderAllowedCourse(ukprn, larsCode, userId, userDisplayName, CancellationToken.None);

        using (new AssertionScope())
        {
            handler.Request.Method.Should().Be(HttpMethod.Delete);
            handler.Request.RequestUri!.AbsolutePath.Should().Be(url);
            handler.Request.Headers.GetValues(Constants.UserIdHeader).Should().ContainSingle().Which.Should().Be(userId);
            handler.Request.Headers.GetValues(Constants.UserDisplayNameHeader).Should().ContainSingle().Which.Should().Be(userDisplayName);
        }
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        public HttpRequestMessage Request { get; private set; } = null!;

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
