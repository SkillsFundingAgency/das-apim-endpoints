using System.Linq;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using NUnit.Framework;
using SFA.DAS.RoatpCourseManagement.InnerApi.Requests;

namespace SFA.DAS.RoatpCourseManagement.UnitTests.InnerApi.Requests
{
    [TestFixture]
    public class PatchProviderCourseRequestTests
    {
        [Test, AutoData]
        public void WhenConstructingPatchProviderCourseRequest_ThenBuildsPatchOperations(ProviderCourseUpdateModel data)
        {
            var request = new PatchProviderCourseRequest(data);

            using (new AssertionScope())
            {
                request.Data.Should().HaveCount(5);
                request.Data.Should().Contain(operation => operation.Path == "ContactUsEmail");
                request.Data.Should().Contain(operation => operation.Path == "ContactUsPhoneNumber");
                request.Data.Should().Contain(operation => operation.Path == "StandardInfoUrl");
                request.Data.Should().Contain(operation => operation.Path == "IsApprovedByRegulator");
                request.Data.Should().Contain(operation => operation.Path == "HasOnlineDeliveryOption");
                request.PatchUrl.Should().Be($"providers/{data.Ukprn}/courses/{data.LarsCode}");
                request.PatchUrl.Should().NotContain("userId=").And.NotContain("userDisplayName=");
            }
        }

        [TestCase("test@test.com", "1234567890", "http://www.google.com", true, true, 5)]
        [TestCase("test@test.com", "1234567890", "http://www.google.com", null, null, 3)]
        [TestCase(null, "1234567890", "http://www.google.com", true, true, 4)]
        [TestCase("test@test.com", null, "http://www.google.com", true, true, 4)]
        [TestCase("test@test.com", "1234567890", "http://www.google.com", true, null, 4)]
        [TestCase("test@test.com", "1234567890", null, true, true, 4)]
        [TestCase("test@test.com", "1234567890", null, null, null, 2)]
        [TestCase("test@test.com", "1234567890", "http://www.google.com", null, null, 3)]
        [TestCase("test@test.com", null, "http://www.google.com", null, null, 2)]
        [TestCase(null, "1234567890", "http://www.google.com", null, null, 2)]
        [TestCase(null, null, "http://www.google.com", true, null, 2)]
        [TestCase(null, "1234567890", "http://www.google.com", true, null, 3)]
        [TestCase("test@test.com", null, "http://www.google.com", true, null, 3)]
        [TestCase("test@test.com", "1234567890", null, true, null, 3)]
        [TestCase(null, null, "http://www.google.com", null, null, 1)]
        [TestCase(null, "1234567890", "http://www.google.com", null, null, 2)]
        [TestCase("test@test.com", null, "http://www.google.com", null, null, 2)]
        [TestCase("test@test.com", "1234567890", null, null, null, 2)]
        [TestCase(null, null, "http://www.google.com", true, null, 2)]
        [TestCase(null, "1234567890", null, true, null, 2)]
        [TestCase("test@test.com", null, null, true, null, 2)]
        [TestCase("test@test.com", null, null, null, null, 1)]
        [TestCase(null, "1234567890", null, null, null, 1)]
        [TestCase(null, null, null, null, null, 0)]
        [TestCase(null, null, null, true, null, 1)]
        [TestCase(null, null, null, null, true, 1)]
        public void WhenBuildingPatchOperations_AndFieldsAreSet_ThenIncludesOnlyThoseFields(string contactUsEmail, string contactUsPhoneNumber, string standardInfoUrl, bool? isApprovedByRegulator, bool? hasOnlineDeliveryOption, int numberOfPatches)
        {
            var model = new ProviderCourseUpdateModel
            {
                ContactUsEmail = contactUsEmail,
                ContactUsPhoneNumber = contactUsPhoneNumber,
                StandardInfoUrl = standardInfoUrl,
                IsApprovedByRegulator = isApprovedByRegulator,
                HasOnlineDeliveryOption = hasOnlineDeliveryOption,
            };
            var request = new PatchProviderCourseRequest(model);

            using (new AssertionScope())
            {
                request.Data.Should().HaveCount(numberOfPatches);
                request.Data.Any(operation => operation.Path == "ContactUsEmail").Should().Be(contactUsEmail != null);
                request.Data.Any(operation => operation.Path == "StandardInfoUrl").Should().Be(standardInfoUrl != null);
                request.Data.Any(operation => operation.Path == "ContactUsPhoneNumber").Should().Be(contactUsPhoneNumber != null);
                request.Data.Any(operation => operation.Path == "IsApprovedByRegulator").Should().Be(isApprovedByRegulator != null);
                request.Data.Any(operation => operation.Path == "HasOnlineDeliveryOption").Should().Be(hasOnlineDeliveryOption != null);
            }
        }
    }
}
