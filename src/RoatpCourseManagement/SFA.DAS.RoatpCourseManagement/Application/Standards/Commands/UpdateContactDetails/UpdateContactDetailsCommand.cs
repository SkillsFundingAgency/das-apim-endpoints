using System.Collections.Generic;
using MediatR;
using SFA.DAS.RoatpCourseManagement.InnerApi.Requests;

namespace SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.UpdateContactDetails
{
    public class UpdateContactDetailsCommand : IRequest<Unit>
    {
        public int Ukprn { get; set; }
        public string LarsCode { get; set; }
        public string UserId { get; set; }
        public string UserDisplayName { get; set; }
        public string ContactUsEmail { get; set; }
        public string ContactUsPhoneNumber { get; set; }
        public string StandardInfoUrl { get; set; }

        public List<PatchOperation> GetPatchOperations()
        {
            var operations = new List<PatchOperation>();

            if (ContactUsEmail != null)
                operations.Add(new PatchOperation { Path = "ContactUsEmail", Value = ContactUsEmail, Op = "replace" });

            if (ContactUsPhoneNumber != null)
                operations.Add(new PatchOperation { Path = "ContactUsPhoneNumber", Value = ContactUsPhoneNumber, Op = "replace" });

            if (StandardInfoUrl != null)
                operations.Add(new PatchOperation { Path = "StandardInfoUrl", Value = StandardInfoUrl, Op = "replace" });

            return operations;
        }
    }
}
