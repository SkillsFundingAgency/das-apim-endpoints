using System.Collections.Generic;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Recruit.Application.EmployerProfile.Queries.GetEmployerProfilesByAccountId;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.EmployerProfiles;

[TestFixture]
internal class WhenHandlingGetEmployerProfilesByAccountId
{
    [Test, MoqAutoData]
    public async Task Then_The_Vacancy_Is_Returned(
        GetEmployerProfilesByAccountIdQuery query,
        List<EmployerProfile> response,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Greedy] GetEmployerProfilesByAccountIdQueryHandler sut)
    {
        // arrange
        GetEmployerByAccountIdProfilesApiRequest? capturedRequest = null;
        recruitApiClient
            .Setup(x => x.Get<List<EmployerProfile>> (It.IsAny<GetEmployerByAccountIdProfilesApiRequest>()))
            .Callback<IGetApiRequest>(x => capturedRequest = x as GetEmployerByAccountIdProfilesApiRequest)
            .ReturnsAsync(response);

        // act
        var result = await sut.Handle(query, CancellationToken.None);

        // assert
        result.EmployerProfiles.Should().BeEquivalentTo(response);
        capturedRequest.Should().NotBeNull();
        capturedRequest.AccountId.Should().Be(query.AccountId);
    }
}
