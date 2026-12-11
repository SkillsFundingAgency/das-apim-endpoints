using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.RoatpCourseManagement.Infrastructure;
using SFA.DAS.RoatpCourseManagement.InnerApi.Requests;

namespace SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.UpdateOnlineDeliveryOption;
public class UpdateOnlineDeliveryOptionCommandHandler(IRoatpCMApiRestClient _roatpCmApiRestClient, ILogger<UpdateOnlineDeliveryOptionCommandHandler> _logger) : IRequestHandler<UpdateOnlineDeliveryOptionCommand, Unit>
{
    public async Task<Unit> Handle(UpdateOnlineDeliveryOptionCommand command, CancellationToken cancellationToken)
    {
        var providerCourseUpdateModel = new ProviderCourseUpdateModel
        {
            Ukprn = command.Ukprn,
            LarsCode = command.LarsCode,
            UserId = command.UserId,
            UserDisplayName = command.UserDisplayName,
            HasOnlineDeliveryOption = command.HasOnlineDeliveryOption
        };

        var patchRequest = new PatchProviderCourseRequest(providerCourseUpdateModel);
        using HttpResponseMessage response = await _roatpCmApiRestClient.PatchProviderCourse(
            command.Ukprn,
            command.LarsCode,
            patchRequest.Data,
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
