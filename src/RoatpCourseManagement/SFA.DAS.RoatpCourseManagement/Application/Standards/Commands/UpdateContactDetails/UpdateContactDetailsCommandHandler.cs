using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.RoatpCourseManagement.Infrastructure;
using SFA.DAS.RoatpCourseManagement.InnerApi.Requests;

namespace SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.UpdateContactDetails;

public class UpdateContactDetailsCommandHandler(IRoatpCMApiRestClient _roatpCmApiRestClient, ILogger<UpdateContactDetailsCommandHandler> _logger) : IRequestHandler<UpdateContactDetailsCommand, Unit>
{
    public async Task<Unit> Handle(UpdateContactDetailsCommand command, CancellationToken cancellationToken)
    {
        var patchUpdateProviderCourse = new ProviderCourseUpdateModel
        {
            Ukprn = command.Ukprn,
            LarsCode = command.LarsCode,
            UserId = command.UserId,
            UserDisplayName = command.UserDisplayName,
            ContactUsEmail = command.ContactUsEmail,
            ContactUsPhoneNumber = command.ContactUsPhoneNumber,
            StandardInfoUrl = command.StandardInfoUrl
        };

        var patchRequest = new PatchProviderCourseRequest(patchUpdateProviderCourse);
        using HttpResponseMessage response = await _roatpCmApiRestClient.PatchProviderCourse(
            command.Ukprn,
            command.LarsCode,
            patchRequest.Data,
            command.UserId,
            command.UserDisplayName,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Update provider course details for LarsCode:{LarsCode} Ukprn: {Ukprn} did not come back with successful response", command.LarsCode, command.Ukprn);
        }

        response.EnsureSuccessStatusCode();
        return Unit.Value;
    }
}
