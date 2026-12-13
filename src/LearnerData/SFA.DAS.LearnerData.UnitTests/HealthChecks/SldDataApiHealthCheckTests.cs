using System.Net;
using System.Security.Authentication;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.LearnerData.Configuration;
using SFA.DAS.LearnerData.HealthChecks;
using SFA.DAS.LearnerData.Services;

namespace SFA.DAS.LearnerData.UnitTests.HealthChecks;

[TestFixture]
public class SldDataApiHealthCheckTests
{
    private Mock<ISldDataApiClient<SLDDataApiConfiguration>> _sldDataApiClient;
    private SldDataApiHealthCheck _sut;

    [SetUp]
    public void SetUp()
    {
        _sldDataApiClient = new Mock<ISldDataApiClient<SLDDataApiConfiguration>>();
        _sut = new SldDataApiHealthCheck(
            _sldDataApiClient.Object,
            Mock.Of<ILogger<SldDataApiHealthCheck>>());
    }

    [Test]
    public async Task CheckHealthAsync_When_Sld_Returns_A_Value_Then_Healthy_With_Duration()
    {
        IGetApiRequest sentRequest = null;
        _sldDataApiClient
            .Setup(x => x.GetWithResponseCode<decimal?>(It.IsAny<IGetApiRequest>()))
            .Callback<IGetApiRequest>(request => sentRequest = request)
            .ReturnsAsync(new ApiResponse<decimal?>(1234.56m, HttpStatusCode.OK, string.Empty));

        var result = await _sut.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Healthy);
        result.Description.Should().Be(SldDataApiHealthCheck.HealthCheckResultDescription);
        result.Data.Should().ContainKey("Duration");
        sentRequest.GetUrl.Should().Be("api/v1.0/lars/get-em-value/60346498/2025-05-01");
    }

    [TestCase(HttpStatusCode.NotFound)]
    [TestCase(HttpStatusCode.BadRequest)]
    [TestCase(HttpStatusCode.InternalServerError)]
    [TestCase(HttpStatusCode.OK)]
    public async Task CheckHealthAsync_When_Sld_Returns_No_Value_Then_Unhealthy_With_Status_And_Duration(HttpStatusCode statusCode)
    {
        _sldDataApiClient
            .Setup(x => x.GetWithResponseCode<decimal?>(It.IsAny<IGetApiRequest>()))
            .ReturnsAsync(new ApiResponse<decimal?>(null, statusCode, "Error content"));

        var result = await _sut.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Be($"SLD returned status {(int)statusCode}");
        result.Data.Should().ContainKey("Duration");
    }

    private static IEnumerable<TestCaseData> FailedCalls()
    {
        yield return new TestCaseData(new HttpRequestException("No such host is known"), "Could not reach SLD")
            .SetName("CheckHealthAsync_When_Sld_Cannot_Be_Reached_Then_Unhealthy");
        yield return new TestCaseData(new HttpRequestException("The SSL connection could not be established", new AuthenticationException("The remote certificate was rejected")), "SLD's certificate did not match a configured thumbprint")
            .SetName("CheckHealthAsync_When_Sld_Certificate_Does_Not_Match_A_Thumbprint_Then_Unhealthy");
        yield return new TestCaseData(new UnauthorizedAccessException("Could not retrieve access token"), "Could not get a token for SLD")
            .SetName("CheckHealthAsync_When_No_Token_Then_Unhealthy");
        yield return new TestCaseData(new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout"), "Timeout waiting for SLD")
            .SetName("CheckHealthAsync_When_Sld_Times_Out_Then_Unhealthy");
        yield return new TestCaseData(new InvalidOperationException("Something else"), "SLD check failed: InvalidOperationException")
            .SetName("CheckHealthAsync_When_Any_Other_Exception_Then_Unhealthy_With_Exception_Type");
    }

    [TestCaseSource(nameof(FailedCalls))]
    public async Task CheckHealthAsync_When_The_Call_Throws_Then_Unhealthy_With_Duration(Exception exception, string expectedDescription)
    {
        _sldDataApiClient
            .Setup(x => x.GetWithResponseCode<decimal?>(It.IsAny<IGetApiRequest>()))
            .ThrowsAsync(exception);

        var result = await _sut.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Be(expectedDescription);
        result.Data.Should().ContainKey("Duration");
    }
}
