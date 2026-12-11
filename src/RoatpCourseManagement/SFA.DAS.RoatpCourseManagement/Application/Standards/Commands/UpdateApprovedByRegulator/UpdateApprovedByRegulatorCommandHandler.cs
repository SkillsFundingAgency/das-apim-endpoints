using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.RoatpCourseManagement.Infrastructure;
using SFA.DAS.RoatpCourseManagement.InnerApi.Requests;

namespace SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.UpdateApprovedByRegulator;

public class UpdateApprovedByRegulatorCommandHandler(IRoatpCMApiRestClient _roatpCmApiRestClient, ILogger<UpdateApprovedByRegulatorCommandHandler> _logger) : IRequestHandler<UpdateApprovedByRegulatorCommand, Unit>
{
    public async Task<Unit> Handle(UpdateApprovedByRegulatorCommand command, CancellationToken cancellationToken)
    {
        var providerCourseUpdateModel = new ProviderCourseUpdateModel
        {
            Ukprn = command.Ukprn,
            LarsCode = command.LarsCode,
            UserId = command.UserId,
            UserDisplayName = command.UserDisplayName,
            IsApprovedByRegulator = command.IsApprovedByRegulator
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
            _logger.LogError("Update approved by regulator for LarsCode:{LarsCode} Ukprn: {Ukprn} did not come back with successful response", command.LarsCode, command.Ukprn);
        }

        response.EnsureSuccessStatusCode();
        return Unit.Value;
    }
}
