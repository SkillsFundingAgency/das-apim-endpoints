using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.RoatpCourseManagement.Infrastructure;

namespace SFA.DAS.RoatpCourseManagement.Application.Locations.Commands.DeleteProviderLocation;

public class DeleteProviderLocationCommandHandler(IRoatpCMApiRestClient _roatpCmApiRestClient) : IRequestHandler<DeleteProviderLocationCommand, ApiResponse<Unit>>
{
    public async Task<ApiResponse<Unit>> Handle(DeleteProviderLocationCommand request, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _roatpCmApiRestClient.DeleteProviderLocation(
            request.Ukprn,
            request.Id,
            request.UserId,
            request.UserDisplayName,
            cancellationToken);

        return new ApiResponse<Unit>(Unit.Value, response.StatusCode, null);
    }
}
