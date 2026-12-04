using System.Reflection;
using FluentAssertions;
using FluentAssertions.Execution;
using Refit;
using SFA.DAS.AdminRoatp.Infrastructure;

namespace SFA.DAS.AdminRoatp.UnitTests.Infrastructure;

public class IRoatpCMApiRestClientTests
{
    [Test]
    public void WhenDeletingProviderAllowedCourse_ThenSendsUserDetailsAsHeaders()
    {
        MethodInfo method = typeof(IRoatpCMApiRestClient).GetMethod(nameof(IRoatpCMApiRestClient.DeleteProviderAllowedCourse))!;
        ParameterInfo[] parameters = method.GetParameters();

        IRoatpCMApiRestClient client = RestService.For<IRoatpCMApiRestClient>("https://localhost/");

        using (new AssertionScope())
        {
            client.Should().NotBeNull();
            method.GetCustomAttribute<DeleteAttribute>()!.Path.Should().Be("/providers/{ukprn}/allowed-courses/{larsCode}");
            parameters.Single(parameter => parameter.Name == "userId").GetCustomAttribute<HeaderAttribute>()!.Header.Should().Be(Constants.UserIdHeader);
            parameters.Single(parameter => parameter.Name == "userDisplayName").GetCustomAttribute<HeaderAttribute>()!.Header.Should().Be(Constants.UserDisplayNameHeader);
        }
    }
}
