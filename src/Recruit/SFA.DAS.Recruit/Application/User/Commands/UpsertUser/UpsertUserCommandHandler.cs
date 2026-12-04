using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.SharedOuterApi.Types.Configuration;

using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Extensions;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.Application.User.Commands.UpsertUser;

public class UpsertUserCommandHandler(IRecruitApiClient<RecruitApiConfiguration> apiClient) : IRequestHandler<UpsertUserCommand>
{
    public async Task Handle(UpsertUserCommand command, CancellationToken cancellationToken)
    {
        var request = new PutUserByIdApiRequest
        {
            Id = command.Id,
            Data = new PutUserRequest
            {
                IdamsUserId = command.User.IdamsUserId, 
                UserType = command.User.UserType?.ToEnum<UserType>(),
                Name = command.User.Name,
                Email = command.User.Email,
                CreatedDate = command.User.CreatedDate,
                LastSignedInDate = command.User.LastSignedInDate,
                EmployerAccountIds = command.User.EmployerAccountIds,
                Ukprn = command.User.Ukprn,
                TransferredVacanciesEmployerRevokedPermissionAlertDismissedOn = command.User.TransferredVacanciesEmployerRevokedPermissionAlertDismissedOn,
                ClosedVacanciesBlockedProviderAlertDismissedOn = command.User.ClosedVacanciesBlockedProviderAlertDismissedOn,
                TransferredVacanciesBlockedProviderAlertDismissedOn = command.User.TransferredVacanciesBlockedProviderAlertDismissedOn,
                ClosedVacanciesWithdrawnByQaAlertDismissedOn = command.User.ClosedVacanciesWithdrawnByQaAlertDismissedOn,
                DfEUserId = command.User.DfEUserId,
            }
        };
        
        var response = await apiClient.PutWithResponseCode<NullResponse>(request);
        response.EnsureSuccessStatusCode();
    }
}