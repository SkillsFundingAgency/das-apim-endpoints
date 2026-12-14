using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using NUnit.Framework;
using RestEase;
using SFA.DAS.RoatpProviderModeration.Application.Infrastructure;
using SFA.DAS.RoatpProviderModeration.Application.InnerApi.Requests;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.RoatpProviderModeration.Application.UnitTests.Infrastructure
{
    [TestFixture]
    public class UpdateProviderDescriptionClientTests
    {
        [Test, MoqAutoData]
        public async Task WhenUpdatingProviderDescription__ThenInvokesApiClient(int ukprn, string userId, string userDisplayName, string providerDescription)
        {
            string url = $"/Providers/{ukprn}";
            List<PatchOperation> operations = new()
            {
                new PatchOperation { Op = "replace", Path = "MarketingInfo", Value = providerDescription }
            };
            StubHttpMessageHandler handler = new(HttpStatusCode.NoContent);
            using HttpClient httpClient = new(handler)
            {
                BaseAddress = new Uri("https://localhost/")
            };
            IRoatpV2ApiClient client = RestClient.For<IRoatpV2ApiClient>(httpClient);

            await client.UpdateProviderDescription(
                ukprn,
                operations,
                userId,
                userDisplayName,
                CancellationToken.None);

            using (new AssertionScope())
            {
                handler.Request.Method.Should().Be(HttpMethod.Patch);
                handler.Request.RequestUri.AbsolutePath.Should().Be(url);
                handler.Request.RequestUri.Query.Should().BeEmpty();
                handler.Request.Headers.GetValues(Constants.UserIdHeader).Should().ContainSingle().Which.Should().Be(userId);
                handler.Request.Headers.GetValues(Constants.UserDisplayNameHeader).Should().ContainSingle().Which.Should().Be(userDisplayName);
                handler.ContentType.Should().Be("application/json-patch+json");
                handler.Body.Should().Contain("\"path\":\"MarketingInfo\"").And.Contain("\"op\":\"replace\"");
            }
        }

        [TestCase(HttpStatusCode.BadRequest)]
        [TestCase(HttpStatusCode.InternalServerError)]
        public async Task WhenUpdatingProviderDescription_AndApiReturnsNonSuccess_ThenThrows(HttpStatusCode statusCode)
        {
            using HttpClient httpClient = new(new StubHttpMessageHandler(statusCode))
            {
                BaseAddress = new Uri("https://localhost/")
            };
            IRoatpV2ApiClient client = RestClient.For<IRoatpV2ApiClient>(httpClient);

            Func<Task> update = () => client.UpdateProviderDescription(
                10000001,
                new List<PatchOperation>
                {
                    new PatchOperation { Op = "replace", Path = "MarketingInfo", Value = "description" }
                },
                "user-id",
                "User Name",
                CancellationToken.None);

            await update.Should().ThrowAsync<ApiException>()
                .Where(exception => exception.StatusCode == statusCode);
        }

        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _statusCode;

            public StubHttpMessageHandler(HttpStatusCode statusCode)
            {
                _statusCode = statusCode;
            }

            public HttpRequestMessage Request { get; private set; }
            public string Body { get; private set; }
            public string ContentType { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Request = request;
                ContentType = request.Content?.Headers.ContentType?.MediaType;
                Body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
                return new HttpResponseMessage(_statusCode)
                {
                    RequestMessage = request
                };
            }
        }
    }
}
