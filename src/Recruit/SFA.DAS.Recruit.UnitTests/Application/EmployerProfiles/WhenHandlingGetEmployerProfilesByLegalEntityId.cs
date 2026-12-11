using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Recruit.Application.EmployerProfile.Queries.GetEmployerProfileByLegalEntityId;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.UnitTests.Application.EmployerProfiles;

[TestFixture]
internal class WhenHandlingGetEmployerProfilesByLegalEntityId
{
    [Test, MoqAutoData]
    public async Task Then_The_Vacancy_Is_Returned(
        GetEmployerProfileByLegalEntityIdQuery query,
        EmployerProfile response,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Greedy] GetEmployerProfileByLegalEntityIdQueryHandler sut)
    {
        // arrange
        GetEmployerProfilesByAccountLegalEntityIdApiRequest? capturedRequest = null;
        recruitApiClient
            .Setup(x => x.Get<EmployerProfile> (It.IsAny<GetEmployerProfilesByAccountLegalEntityIdApiRequest>()))
            .Callback<IGetApiRequest>(x => capturedRequest = x as GetEmployerProfilesByAccountLegalEntityIdApiRequest)
            .ReturnsAsync(response);

        // act
        var result = await sut.Handle(query, CancellationToken.None);

        // assert
        result.EmployerProfile.Should().BeEquivalentTo(response);
        capturedRequest.Should().NotBeNull();
        capturedRequest!.AccountLegalEntityId.Should().Be(query.AccountLegalEntityId);
    }
}
