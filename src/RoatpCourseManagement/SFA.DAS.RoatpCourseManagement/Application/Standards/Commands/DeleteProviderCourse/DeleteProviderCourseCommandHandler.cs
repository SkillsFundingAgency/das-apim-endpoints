using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.RoatpCourseManagement.Infrastructure;

namespace SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.DeleteProviderCourse;

public class DeleteProviderCourseCommandHandler(IRoatpCMApiRestClient _roatpCmApiRestClient) : IRequestHandler<DeleteProviderCourseCommand, Unit>
{
    public async Task<Unit> Handle(DeleteProviderCourseCommand request, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _roatpCmApiRestClient.DeleteProviderCourse(
            request.Ukprn,
            request.LarsCode,
            request.UserId,
            request.UserDisplayName,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        return Unit.Value;
    }
}
