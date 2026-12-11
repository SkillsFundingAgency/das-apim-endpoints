using System.Linq;
using FluentAssertions;
using FluentAssertions.Execution;
using NUnit.Framework;
using SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.UpdateContactDetails;

namespace SFA.DAS.RoatpCourseManagement.UnitTests.Application.Standards.Commands
{
    [TestFixture]
    public class UpdateContactDetailsCommandTests
    {
        [TestCase("test@test.com", "1234567890", "http://www.google.com", 3)]
        [TestCase("test@test.com", "1234567890", null, 2)]
        [TestCase("test@test.com", null, "http://www.google.com", 2)]
        [TestCase(null, "1234567890", "http://www.google.com", 2)]
        [TestCase("test@test.com", null, null, 1)]
        [TestCase(null, "1234567890", null, 1)]
        [TestCase(null, null, "http://www.google.com", 1)]
        [TestCase(null, null, null, 0)]
        public void WhenBuildingPatchOperations_AndFieldsAreSet_ThenIncludesOnlyThoseFields(string contactUsEmail, string contactUsPhoneNumber, string standardInfoUrl, int numberOfPatches)
        {
            var command = new UpdateContactDetailsCommand
            {
                ContactUsEmail = contactUsEmail,
                ContactUsPhoneNumber = contactUsPhoneNumber,
                StandardInfoUrl = standardInfoUrl
            };

            var operations = command.GetPatchOperations();

            using (new AssertionScope())
            {
                operations.Should().HaveCount(numberOfPatches);
                operations.Any(operation => operation.Path == "ContactUsEmail").Should().Be(contactUsEmail != null);
                operations.Any(operation => operation.Path == "ContactUsPhoneNumber").Should().Be(contactUsPhoneNumber != null);
                operations.Any(operation => operation.Path == "StandardInfoUrl").Should().Be(standardInfoUrl != null);
            }
        }
    }
}
