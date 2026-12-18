using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.ApplicationInsights.AspNetCore.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SFA.DAS.Approvals.Api.AppStart;
using SFA.DAS.Approvals.Application.SelectMultiple.Commands;
using SFA.DAS.Approvals.Application.SelectMultiple.Queries;
using SFA.DAS.Approvals.ErrorHandling;

namespace SFA.DAS.Approvals.Api.UnitTests.Controllers.SelectMultiple;

public class WhenReturningSecurityHeaders
{
    [TestCase("/SelectMultiple/Validate", "{}", StatusCodes.Status200OK)]
    [TestCase("/SelectMultiple/AddDraftApprenticeships", "{}", StatusCodes.Status200OK)]
    [TestCase("/SelectMultiple/Validate", "invalid", StatusCodes.Status400BadRequest)]
    [TestCase("/SelectMultiple/AddDraftApprenticeships", "{\"providerId\":1234}", StatusCodes.Status400BadRequest)]
    public async Task Then_The_Response_Contains_The_Security_Headers(string path, string body, int expectedStatus)
    {
        using var host = await StartHost();
        using var content = new MemoryStream(Encoding.UTF8.GetBytes(body));

        var context = await host.GetTestServer().SendAsync(http =>
        {
            http.Request.Scheme = "https";
            http.Request.Host = new HostString("approvals.example.org");
            http.Request.Method = HttpMethods.Post;
            http.Request.Path = path;
            http.Request.ContentType = "application/json";
            http.Request.Body = content;
            http.Request.ContentLength = content.Length;
            http.Response.Headers["Request-Context"] = "appId=example";
            http.Response.Headers["X-Powered-By"] = "ASP.NET";
        });

        context.Response.StatusCode.Should().Be(expectedStatus);
        var headers = context.Response.Headers;
        headers.StrictTransportSecurity.ToString().Should().Be("max-age=31536000; includeSubDomains");
        headers.XFrameOptions.ToString().Should().Be("DENY");
        headers.XContentTypeOptions.ToString().Should().Be("nosniff");
        headers["X-Permitted-Cross-Domain-Policies"].ToString().Should().Be("none");
        headers.XXSSProtection.ToString().Should().Be("0");
        headers.ContentSecurityPolicy.ToString().Should().Be("default-src 'none'; frame-ancestors 'none'");
        headers["Referrer-Policy"].ToString().Should().Be("no-referrer");
        headers["Permissions-Policy"].ToString().Should().Be("geolocation=(), microphone=(), camera=()");
        headers.ContainsKey("Request-Context").Should().BeFalse();
        headers.ContainsKey("X-Powered-By").Should().BeFalse();
    }

    [Test]
    public async Task Then_Swagger_Can_Load_Its_Own_Assets_And_Http_Does_Not_Enable_Hsts()
    {
        using var host = await StartHost();
        using var client = host.GetTestClient();

        using var response = await client.GetAsync("/index.html");

        response.EnsureSuccessStatusCode();
        response.Headers.Contains("Strict-Transport-Security").Should().BeFalse();
        response.Headers.GetValues("Content-Security-Policy").Should().ContainSingle()
            .Which.Should().Contain("default-src 'self'").And.Contain("frame-ancestors 'none'");
    }

    [Test]
    public async Task Then_Development_Responses_Skip_Hsts_And_Remove_Headers_Added_Downstream()
    {
        using var host = await new HostBuilder().ConfigureWebHost(web => web
            .UseEnvironment(Environments.Development)
            .UseTestServer()
            .Configure(app =>
            {
                app.UseApprovalsSecurityHeaders();
                app.Run(context =>
                {
                    context.Response.Headers["X-Powered-By"] = "ASP.NET";
                    context.Response.Headers["Request-Context"] = "appId=example";
                    return Task.CompletedTask;
                });
            })).StartAsync();
        using var client = host.GetTestClient();

        using var response = await client.GetAsync("https://approvals.example.org/");

        response.EnsureSuccessStatusCode();
        response.Headers.Contains("Strict-Transport-Security").Should().BeFalse();
        response.Headers.Contains("X-Powered-By").Should().BeFalse();
        response.Headers.Contains("Request-Context").Should().BeFalse();
    }

    [Test]
    public async Task Then_Application_Insights_Response_Header_Injection_Is_Disabled()
    {
        using var host = await StartHost();

        var options = host.Services.GetRequiredService<IOptions<ApplicationInsightsServiceOptions>>().Value;

        options.RequestCollectionOptions.InjectResponseHeaders.Should().BeFalse();
    }

    private static Task<IHost> StartHost()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(x => x.Send(It.IsAny<ValidateSelectMultipleLearnerRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidateSelectMultipleLearnerRecordsQueryResult());
        mediator.Setup(x => x.Send(It.IsAny<SelectMultipleAddDraftApprenticeshipsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SelectMultipleAddDraftApprenticeshipsResult());
        mediator.Setup(x => x.Send(It.Is<SelectMultipleAddDraftApprenticeshipsCommand>(c => c.ProviderId == 1234), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BulkUploadApimDomainException("{}"));

        return new HostBuilder().ConfigureWebHost(web => web
            .UseTestServer()
            .UseEnvironment("LOCAL_ACCEPTANCE_TESTS")
            .UseStartup<Startup>()
            .ConfigureTestServices(services => services.AddSingleton(mediator.Object)))
            .StartAsync();
    }
}
