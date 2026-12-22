using Microsoft.AspNetCore.Http.HttpResults;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.RecruitJobs.Api.Controllers;
using SFA.DAS.RecruitJobs.Api.Models;
using System.Threading;

namespace SFA.DAS.RecruitJobs.Api.UnitTests.Controllers.VacancyControllerTests;

[TestFixture]
public class WhenGettingManyVacancies
{
    [Test, MoqAutoData]
    public async Task Then_The_Page_And_Page_Size_Are_Forwarded_And_Results_Are_Returned(
        short page,
        short pageSize,
        PagedResponseOfVacancySearchIndexResponse response,
        [Frozen] Mock<Recruit.Contracts.Client.IRecruitApiClient<Recruit.Contracts.Client.RecruitApiConfiguration>> recruitApiClient,
        [Greedy] VacanciesController sut)
    {
        response.Items = [new VacancySearchIndexResponse()];
        GetVacanciesApiRequest? capturedRequest = null;
        recruitApiClient
            .Setup(x => x.Get<PagedResponseOfVacancySearchIndexResponse>(It.IsAny<GetVacanciesApiRequest>()))
            .Callback<IGetApiRequest>(request => capturedRequest = request as GetVacanciesApiRequest)
            .ReturnsAsync(response);

        var result = await sut.GetMany(recruitApiClient.Object, page, pageSize, CancellationToken.None);

        capturedRequest.Should().BeEquivalentTo(new GetVacanciesApiRequest(page, pageSize));
        result.Should().BeOfType<Ok<DataResponse<PagedResponseOfVacancySearchIndexResponse>>>()
            .Which.Value.Data.Should().BeEquivalentTo(response);
    }

    [Test, MoqAutoData]
    public async Task Then_NotFound_Is_Returned_When_The_Response_Is_Null(
        short page,
        short pageSize,
        [Frozen] Mock<Recruit.Contracts.Client.IRecruitApiClient<Recruit.Contracts.Client.RecruitApiConfiguration>> recruitApiClient,
        [Greedy] VacanciesController sut)
    {
        recruitApiClient
            .Setup(x => x.Get<PagedResponseOfVacancySearchIndexResponse>(It.IsAny<GetVacanciesApiRequest>()))
            .ReturnsAsync((PagedResponseOfVacancySearchIndexResponse)null!);

        var result = await sut.GetMany(recruitApiClient.Object, page, pageSize, CancellationToken.None);

        result.Should().BeOfType<NotFound>();
    }

    [Test, MoqAutoData]
    public async Task Then_NotFound_Is_Returned_When_The_Response_Has_No_Items(
        short page,
        short pageSize,
        PagedResponseOfVacancySearchIndexResponse response,
        [Frozen] Mock<Recruit.Contracts.Client.IRecruitApiClient<Recruit.Contracts.Client.RecruitApiConfiguration>> recruitApiClient,
        [Greedy] VacanciesController sut)
    {
        response.Items = [];
        recruitApiClient
            .Setup(x => x.Get<PagedResponseOfVacancySearchIndexResponse>(It.IsAny<GetVacanciesApiRequest>()))
            .ReturnsAsync(response);

        var result = await sut.GetMany(recruitApiClient.Object, page, pageSize, CancellationToken.None);

        result.Should().BeOfType<NotFound>();
    }
}
