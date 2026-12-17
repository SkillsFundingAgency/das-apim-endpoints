using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.RoatpCourseManagement.Infrastructure;

namespace SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.UpdateOnlineDeliveryOption;
public class UpdateOnlineDeliveryOptionCommandHandler(IRoatpCMApiRestClient _roatpCmApiRestClient, ILogger<UpdateOnlineDeliveryOptionCommandHandler> _logger) : IRequestHandler<UpdateOnlineDeliveryOptionCommand, Unit>
{
    public async Task<Unit> Handle(UpdateOnlineDeliveryOptionCommand command, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _roatpCmApiRestClient.PatchProviderCourse(
            command.Ukprn,
            command.LarsCode,
            command.GetPatchOperations(),
            command.UserId,
            command.UserDisplayName,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Update online delivery option for LarsCode:{LarsCode} Ukprn: {Ukprn} did not come back with successful response", command.LarsCode, command.Ukprn);
        }

        response.EnsureSuccessStatusCode();
        return Unit.Value;
    }
}
