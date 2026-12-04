using System.Collections.Generic;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Recruit.Application.Report.Query.GetReportsByUkprn;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.UnitTests.Application.Reports;

[TestFixture]
internal class WhenHandlingGetReportsByUkprnQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Vacancy_Is_Returned(
        GetReportsByUkprnQuery query,
        List<Report> response,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        [Greedy] GetReportsByUkprnQueryHandler sut)
    {
        // arrange
        GetReportsByUkprnProviderApiRequest? capturedRequest = null;
        recruitApiClient
            .Setup(x => x.Get<List<Report>>(It.IsAny<GetReportsByUkprnProviderApiRequest>()))
            .Callback<IGetApiRequest>(x => capturedRequest = x as GetReportsByUkprnProviderApiRequest)
            .ReturnsAsync(response);

        // act
        var result = await sut.Handle(query, CancellationToken.None);

        // assert
        result.Reports.Should().BeEquivalentTo(response);
        capturedRequest.Should().NotBeNull();
        capturedRequest!.Ukprn.Should().Be(query.Ukprn);
        capturedRequest.GetUrl.Should().Be($"api/reports/{query.Ukprn}/provider");
    }
}