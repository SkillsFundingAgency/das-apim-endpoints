using System.Net;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Recruit.Application.EmployerProfile.Commands.PostEmployerProfile;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.UnitTests.Application.EmployerProfiles;

[TestFixture]
internal class WhenHandlingPostEmployerProfilesCommand
{
    [Test, MoqAutoData]
    public async Task Then_The_Vacancy_Is_Returned(
        PostEmployerProfileCommand command,
        EmployerProfile response,
        [Frozen] Mock<IRecruitApiClient<RecruitApiConfiguration>> recruitApiClient,
        [Greedy] PostEmployerProfileCommandHandler sut)
    {
        // arrange
        PutEmployerProfilesByAccountLegalEntityIdApiRequest? capturedRequest = null;
        recruitApiClient
            .Setup(x => x.PutWithResponseCode<EmployerProfile>(It.IsAny<PutEmployerProfilesByAccountLegalEntityIdApiRequest>()))
            .Callback<IPutApiRequest>(x => capturedRequest = x as PutEmployerProfilesByAccountLegalEntityIdApiRequest)
            .ReturnsAsync(new ApiResponse<EmployerProfile>(response, HttpStatusCode.OK, string.Empty));

        // act
        await sut.Handle(command, CancellationToken.None);

        // assert
        capturedRequest.Should().NotBeNull();
        capturedRequest.AccountLegalEntityId.Should().Be(command.AccountLegalEntityId);
        capturedRequest.Data.Should().BeEquivalentTo(command, opt => opt.Excluding(x => x.AccountLegalEntityId));
    }
}
