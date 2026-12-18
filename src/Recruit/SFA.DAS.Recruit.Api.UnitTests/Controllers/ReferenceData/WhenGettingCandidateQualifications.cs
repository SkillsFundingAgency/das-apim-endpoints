using System.Collections.Generic;
using Microsoft.AspNetCore.Http.HttpResults;
using SFA.DAS.Recruit.Api.Controllers;
using SFA.DAS.Recruit.Contracts.ApiRequests;

namespace SFA.DAS.Recruit.Api.UnitTests.Controllers.ReferenceData;

public class WhenGettingCandidateQualifications
{
    [Test, MoqAutoData]
    public async Task Then_The_Qualifications_Are_Returned(
        List<string> expectedQualifications,
        Mock<IRecruitApiClient> recruitApiClient,
        [Greedy] ReferenceDataController sut)
    {
        // arrange
        recruitApiClient
            .Setup(x => x.Get<List<string>>(It.IsAny<GetReferencedataCandidateQualificationsApiRequest>()))
            .ReturnsAsync(expectedQualifications);

        // act
        var response = await sut.GetCandidateQualifications(recruitApiClient.Object) as Ok<List<string>>;
        var payload = response?.Value;

        // assert
        payload.Should().BeEquivalentTo(expectedQualifications);
    }
}