using FluentAssertions;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.EmployerFinanceJobs.UnitTests.InnerApi.Requests;

[TestFixture]
internal class WhenBuildingTheGetFirstApprovedApprenticeshipRequest
{
    [Test, MoqAutoData]
    public void Then_The_Url_Uses_The_Apprenticeships_Search_Sorted_By_AgreedOn(long accountId, long providerId)
    {
        var request = new GetFirstApprovedApprenticeshipRequest(accountId, providerId);

        request.GetUrl.Should().Be(
            $"api/apprenticeships?accountId={accountId}&providerId={providerId}&sortField=AgreedOn&reverseSort=True&pageNumber=1&pageItemCount=1");
    }
}
