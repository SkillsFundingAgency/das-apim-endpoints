using System.Collections.Generic;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Api.Controllers;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Api.UnitTests.Controllers.ProhibitedContent;

public class WhenGettingBannedPhrases
{
    [Test, MoqAutoData]
    public async Task Then_The_Phrases_List_Is_Returned(
        List<string> bannedPhrases,
        Mock<IRecruitApiClient> recruitInnerClient,
        [Greedy] ProhibitedContentController sut)
    {
        // arrange
        var response = new ApiResponse<List<string>>(bannedPhrases, HttpStatusCode.OK, null);
        GetProhibitedcontentByContentTypeApiRequest? capturedRequest = null;
        recruitInnerClient
            .Setup(x => x.GetWithResponseCode<List<string>>(It.Is<GetProhibitedcontentByContentTypeApiRequest>(c => c.ContentType == ProhibitedContentType.BannedPhrases)))
            .Callback<IGetApiRequest>(x => capturedRequest = x as GetProhibitedcontentByContentTypeApiRequest)
            .ReturnsAsync(response);

        // act
        var result = await sut.GetBannedPhrases(recruitInnerClient.Object) as OkObjectResult;

        // assert
        capturedRequest.Should().NotBeNull();
        capturedRequest!.GetUrl.Should().Be("api/prohibitedcontent/BannedPhrases");
        
        result.Should().NotBeNull();
        var items = result.Value as List<string>;
        items.Should().BeEquivalentTo(bannedPhrases);
    }
    
    [Test, MoqAutoData]
    public async Task Then_No_Results_Are_Returned_When_There_Is_An_Issue(
        Mock<IRecruitApiClient> recruitInnerClient,
        [Greedy] ProhibitedContentController sut)
    {
        // arrange
        var response = new ApiResponse<List<string>>(null!, HttpStatusCode.InternalServerError, "some issue");
        recruitInnerClient
            .Setup(x => x.GetWithResponseCode<List<string>>(It.Is<GetProhibitedcontentByContentTypeApiRequest>(c => c.ContentType == ProhibitedContentType.BannedPhrases)))
            .ReturnsAsync(response);

        // act
        var result = await sut.GetBannedPhrases(recruitInnerClient.Object) as OkObjectResult;

        // assert
        result.Should().NotBeNull();
        result.Value.Should().BeEquivalentTo(new List<string>());
    }
}