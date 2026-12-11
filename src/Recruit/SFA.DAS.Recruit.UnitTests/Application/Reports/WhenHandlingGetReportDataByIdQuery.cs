using System.Collections.Generic;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Recruit.Application.Report.Query.GetReportDataById;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.Reports;

[TestFixture]
internal class WhenHandlingGetReportDataByIdQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Report_Data_Is_Returned(
        GetReportDataByIdQuery query,
        List<ApplicationSummaryReport> reports,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Greedy] GetReportDataByIdQueryHandler sut)
    {
        var response = new GetApplicationSummaryReportResponse { Reports = reports };
        GetReportsApplicationSummaryByReportIdDataApiRequest? capturedRequest = null;
        recruitApiClient
            .Setup(x => x.Get<GetApplicationSummaryReportResponse>(It.IsAny<GetReportsApplicationSummaryByReportIdDataApiRequest>()))
            .Callback<IGetApiRequest>(x => capturedRequest = x as GetReportsApplicationSummaryByReportIdDataApiRequest)
            .ReturnsAsync(response);

        var result = await sut.Handle(query, CancellationToken.None);

        result.Reports.Should().BeEquivalentTo(reports);
        capturedRequest.Should().NotBeNull();
        capturedRequest!.ReportId.Should().Be(query.ReportId);
    }

    [Test, MoqAutoData]
    public async Task Then_When_Response_Is_Null_Returns_Empty_List(
        GetReportDataByIdQuery query,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Greedy] GetReportDataByIdQueryHandler sut)
    {
        recruitApiClient
            .Setup(x => x.Get<GetApplicationSummaryReportResponse>(It.IsAny<GetReportsApplicationSummaryByReportIdDataApiRequest>()))
            .ReturnsAsync((GetApplicationSummaryReportResponse)null!);

        var result = await sut.Handle(query, CancellationToken.None);

        result.Reports.Should().BeEmpty();
    }
}
