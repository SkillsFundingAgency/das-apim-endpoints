using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using NUnit.Framework;
using RestEase;
using SFA.DAS.RoatpProviderModeration.Application.Infrastructure;
using SFA.DAS.RoatpProviderModeration.Application.InnerApi.Requests;

namespace SFA.DAS.RoatpProviderModeration.Application.UnitTests.Infrastructure
{
    [TestFixture]
    public class UpdateProviderDescriptionClientTests
    {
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
                "user-id",
                "User Name",
                new List<PatchOperation>
                {
                    new PatchOperation { Op = "replace", Path = "MarketingInfo", Value = "description" }
                },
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

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(new HttpResponseMessage(_statusCode)
                {
                    RequestMessage = request
                });
            }
        }
    }
}
