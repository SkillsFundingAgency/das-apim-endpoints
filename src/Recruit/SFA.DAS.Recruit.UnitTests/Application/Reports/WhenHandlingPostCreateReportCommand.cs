using System.Net;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Application.Report.Command.PostCreateReport;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.UnitTests.Application.Reports;

[TestFixture]
internal class WhenHandlingPostCreateReportCommand
{
    [Test, MoqAutoData]
    public async Task Then_The_Vacancy_Is_Returned(
        PostCreateReportCommand command,
        Report response,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        [Greedy] PostCreateReportCommandHandler sut)
    {
        // arrange
        PostReportsApiRequest? capturedRequest = null;
        recruitApiClient
            .Setup(x => x.PostWithResponseCode<Report>(It.IsAny<PostReportsApiRequest>(), true))
            .Callback<IPostApiRequest, bool>((x, _) => capturedRequest = x as PostReportsApiRequest)
            .ReturnsAsync(new ApiResponse<Report>(response, HttpStatusCode.OK, string.Empty));

        // act
        await sut.Handle(command, CancellationToken.None);

        // assert
        capturedRequest.Should().NotBeNull();
        capturedRequest.Data.Should().BeEquivalentTo(command);
    }
}