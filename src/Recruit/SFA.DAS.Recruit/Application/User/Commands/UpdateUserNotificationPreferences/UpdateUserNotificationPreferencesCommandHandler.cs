using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.User.Commands.UpdateUserNotificationPreferences;

public class UpdateUserNotificationPreferencesCommandHandler(IRecruitApiClient apiClient) : IRequestHandler<UpdateUserNotificationPreferencesCommand, bool>
{
    public async Task<bool> Handle(UpdateUserNotificationPreferencesCommand command, CancellationToken cancellationToken)
    {
        var patch = new JsonPatchDocument<RecruitUser>();
        patch.Replace(x => x.NotificationPreferences, command.NotificationPreferences);
        var response = await apiClient.PatchWithResponseCode(new PatchUserByIdApiRequest
        {
            Id = command.Id,
            Data = patch
        });
        
        return response.StatusCode == HttpStatusCode.OK;
    }
}