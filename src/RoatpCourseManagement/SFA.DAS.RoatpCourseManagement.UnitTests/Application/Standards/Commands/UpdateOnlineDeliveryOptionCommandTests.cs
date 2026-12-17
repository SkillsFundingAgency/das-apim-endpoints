using System.Linq;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using NUnit.Framework;
using SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.UpdateOnlineDeliveryOption;

namespace SFA.DAS.RoatpCourseManagement.UnitTests.Application.Standards.Commands;

[TestFixture]
public class UpdateOnlineDeliveryOptionCommandTests
{
    [Test, AutoData]
    public void WhenBuildingPatchOperations_ThenIncludesOnlineDeliveryOption(UpdateOnlineDeliveryOptionCommand command)
    {
        var operations = command.GetPatchOperations();

        using (new AssertionScope())
        {
            operations.Should().ContainSingle();
            operations.Single().Path.Should().Be("HasOnlineDeliveryOption");
            operations.Single().Op.Should().Be("replace");
            operations.Single().Value.Should().Be(command.HasOnlineDeliveryOption);
        }
    }
}
