using System.Collections.Generic;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Api.Controllers;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Api.UnitTests.Controllers.ProhibitedContent;

public class WhenGettingProfanities
{
    [Test, MoqAutoData]
    public async Task Then_The_Profanities_List_Is_Returned(
        List<string> profanities,
        Mock<IRecruitApiClient> recruitInnerClient,
        [Greedy] ProhibitedContentController sut)
    {
        // arrange
        var response = new ApiResponse<List<string>>(profanities, HttpStatusCode.OK, null);
        GetProhibitedcontentByContentTypeApiRequest? capturedRequest = null;
        recruitInnerClient
            .Setup(x => x.GetWithResponseCode<List<string>>(It.Is<GetProhibitedcontentByContentTypeApiRequest>(c => c.ContentType == ProhibitedContentType.Profanity)))
            .Callback<IGetApiRequest>(x => capturedRequest = x as GetProhibitedcontentByContentTypeApiRequest)
            .ReturnsAsync(response);

        // act
        var result = await sut.GetProfanities(recruitInnerClient.Object) as OkObjectResult;

        // assert
        capturedRequest.Should().NotBeNull();
        capturedRequest!.GetUrl.Should().Be("api/prohibitedcontent/Profanity");
        
        result.Should().NotBeNull();
        var items = result.Value as List<string>;
        items.Should().BeEquivalentTo(profanities);
    }
    
    [Test, MoqAutoData]
    public async Task Then_No_Results_Are_Returned_When_There_Is_An_Issue(
        Mock<IRecruitApiClient> recruitInnerClient,
        [Greedy] ProhibitedContentController sut)
    {
        // arrange
        var response = new ApiResponse<List<string>>(null!, HttpStatusCode.InternalServerError, "some issue");
        recruitInnerClient
            .Setup(x => x.GetWithResponseCode<List<string>>(It.Is<GetProhibitedcontentByContentTypeApiRequest>(c => c.ContentType == ProhibitedContentType.Profanity)))
            .ReturnsAsync(response);

        // act
        var result = await sut.GetProfanities(recruitInnerClient.Object) as OkObjectResult;

        // assert
        result.Should().NotBeNull();
        result.Value.Should().BeEquivalentTo(new List<string>());
    }
}