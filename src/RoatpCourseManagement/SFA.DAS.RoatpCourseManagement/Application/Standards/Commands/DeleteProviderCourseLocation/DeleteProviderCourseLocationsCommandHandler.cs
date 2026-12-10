using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.RoatpCourseManagement.Infrastructure;

namespace SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.DeleteProviderCourseLocation
{
    public class DeleteProviderCourseLocationsCommandHandler(IRoatpCMApiRestClient _roatpCmApiRestClient) : IRequestHandler<DeleteProviderCourseLocationCommand, Unit>
    {
        public async Task<Unit> Handle(DeleteProviderCourseLocationCommand request, CancellationToken cancellationToken)
        {
            using HttpResponseMessage response = await _roatpCmApiRestClient.DeleteProviderCourseLocation(
                request.Ukprn,
                request.LarsCode,
                request.Id,
                request.UserId,
                request.UserDisplayName,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            return Unit.Value;
        }
    }
}
