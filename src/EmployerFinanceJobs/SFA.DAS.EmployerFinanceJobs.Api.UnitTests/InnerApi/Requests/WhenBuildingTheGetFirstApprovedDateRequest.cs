using FluentAssertions;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.EmployerFinanceJobs.UnitTests.InnerApi.Requests;

[TestFixture]
internal class WhenBuildingTheGetFirstApprovedDateRequest
{
    [Test, MoqAutoData]
    public void Then_The_Correct_Url_Is_Generated(long accountId, long providerId)
    {
        var request = new GetFirstApprovedDateRequest(accountId, providerId);

        request.GetUrl.Should().Be($"api/apprenticeships/first-approved-date?accountId={accountId}&providerId={providerId}");
    }
}
