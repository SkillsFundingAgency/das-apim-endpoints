using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.RoatpCourseManagement.Infrastructure;

namespace SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.BulkDeleteProviderCourseLocations
{
    public class BulkDeleteProviderCourseLocationsCommandHandler : IRequestHandler<BulkDeleteProviderCourseLocationsCommand, Unit>
    {
        private readonly IRoatpCMApiRestClient _roatpCmApiRestClient;

        public BulkDeleteProviderCourseLocationsCommandHandler(IRoatpCMApiRestClient roatpCmApiRestClient)
        {
            _roatpCmApiRestClient = roatpCmApiRestClient;
        }

        public async Task<Unit> Handle(BulkDeleteProviderCourseLocationsCommand request, CancellationToken cancellationToken)
        {
            using HttpResponseMessage response = await _roatpCmApiRestClient.BulkDeleteProviderCourseLocations(
                request.Ukprn,
                request.LarsCode,
                request.DeleteProviderCourseLocationOption,
                request.UserId,
                request.UserDisplayName,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            return Unit.Value;
        }
    }
}
