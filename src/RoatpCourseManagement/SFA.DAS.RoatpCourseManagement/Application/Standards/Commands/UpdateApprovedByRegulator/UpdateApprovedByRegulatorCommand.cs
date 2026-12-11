using System.Collections.Generic;
using MediatR;
using SFA.DAS.RoatpCourseManagement.InnerApi.Requests;

namespace SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.UpdateApprovedByRegulator
{
    public class UpdateApprovedByRegulatorCommand : IRequest<Unit>
    {
        public int Ukprn { get; set; }
        public string LarsCode { get; set; }
        public string UserId { get; set; }
        public string UserDisplayName { get; set; }
        public bool IsApprovedByRegulator { get; set; }

        public List<PatchOperation> GetPatchOperations()
        {
            return new List<PatchOperation>
            {
                new PatchOperation { Path = "IsApprovedByRegulator", Value = IsApprovedByRegulator, Op = "replace" }
            };
        }
    }
}
