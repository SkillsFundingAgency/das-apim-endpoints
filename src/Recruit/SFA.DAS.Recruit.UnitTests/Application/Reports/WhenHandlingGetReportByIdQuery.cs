using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Recruit.Application.Report.Query.GetReportById;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.UnitTests.Application.Reports;

[TestFixture]
internal class WhenHandlingGetReportByIdQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Vacancy_Is_Returned(
        GetReportByIdQuery query,
        Report response,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        [Greedy] GetReportByIdQueryHandler sut)
    {
        // arrange
        GetReportsByReportIdApiRequest? capturedRequest = null;
        recruitApiClient
            .Setup(x => x.Get<Report>(It.IsAny<GetReportsByReportIdApiRequest>()))
            .Callback<IGetApiRequest>(x => capturedRequest = x as GetReportsByReportIdApiRequest)
            .ReturnsAsync(response);

        // act
        var result = await sut.Handle(query, CancellationToken.None);

        // assert
        result.Report.Should().BeEquivalentTo(response);
        capturedRequest.Should().NotBeNull();
        capturedRequest!.ReportId.Should().Be(query.ReportId);
    }
}