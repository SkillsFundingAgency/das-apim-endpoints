using System.Net;
using System.Net.Http;
using System.Threading;
using FluentAssertions;
using FluentAssertions.Execution;
using NUnit.Framework;
using RestEase;
using SFA.DAS.RoatpOversight.Application.Commands.CreateProvider;
using SFA.DAS.RoatpOversight.Infrastructure;

namespace SFA.DAS.RoatpOversight.UnitTests.Infrastructure;

[TestFixture]
public class IRoatpV2ApiClientTests
{
    [Test]
    public async Task WhenCreatingProvider_ThenSendsUserDetailsInBody()
    {
        CreateProviderCommand command = new()
        {
            Ukprn = 10000001,
            LegalName = "Legal name",
            TradingName = "Trading name",
            UserId = "user-id",
            UserDisplayName = "José"
        };
        StubHttpMessageHandler handler = new();
        using HttpClient httpClient = new(handler)
        {
            BaseAddress = new Uri("https://localhost/")
        };
        IRoatpV2ApiClient client = RestClient.For<IRoatpV2ApiClient>(httpClient);

        await client.CreateProvider(command, CancellationToken.None);

        using (new AssertionScope())
        {
            Uri requestUri = handler.Request.RequestUri!;
            handler.Request.Method.Should().Be(HttpMethod.Post);
            requestUri.AbsolutePath.Should().Be("/Providers");
            requestUri.Query.Should().BeEmpty();
            handler.Body.Should().Contain(command.UserId);
            handler.Body.Should().Contain(command.UserDisplayName);
        }
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        public HttpRequestMessage Request { get; private set; } = null!;
        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content == null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                RequestMessage = request
            };
        }
    }
}
