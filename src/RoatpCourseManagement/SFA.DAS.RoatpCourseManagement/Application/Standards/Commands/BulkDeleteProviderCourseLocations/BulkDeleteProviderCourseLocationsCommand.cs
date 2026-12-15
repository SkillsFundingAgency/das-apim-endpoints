using MediatR;
using SFA.DAS.RoatpCourseManagement.InnerApi.Models.DeleteProviderCourseLocations;

namespace SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.BulkDeleteProviderCourseLocations
{
    public class BulkDeleteProviderCourseLocationsCommand : IRequest<Unit>
    {
        public int Ukprn { get; set; }
        public string LarsCode { get; set; }
        public string UserId { get; set; }
        public string UserDisplayName { get; set; }
        public DeleteProviderCourseLocationOption DeleteProviderCourseLocationOption { get; set; }
    }
}
