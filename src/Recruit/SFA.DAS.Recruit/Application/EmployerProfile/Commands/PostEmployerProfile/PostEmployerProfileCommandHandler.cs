using System.Threading;
using System.Threading.Tasks;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.Application.EmployerProfile.Commands.PostEmployerProfile;

public class PostEmployerProfileCommandHandler(IRecruitApiClient<RecruitApiConfiguration> recruitApiClient) : MediatR.IRequestHandler<PostEmployerProfileCommand>
{
    public async Task Handle(PostEmployerProfileCommand command, CancellationToken cancellationToken)
    {
        var request = new PutEmployerProfilesByAccountLegalEntityIdApiRequest
        {
            AccountLegalEntityId = command.AccountLegalEntityId,
            Data = new PutEmployerProfileRequest
            {
                AccountId = command.AccountId,
                TradingName = command.TradingName,
                AboutOrganisation = command.AboutOrganisation
            }
        };
        var response = await recruitApiClient.PutWithResponseCode<Contracts.ApiResponses.EmployerProfile>(request);
        response.EnsureSuccessStatusCode();
    }
}
