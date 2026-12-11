using System.Linq;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using NUnit.Framework;
using SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.UpdateApprovedByRegulator;

namespace SFA.DAS.RoatpCourseManagement.UnitTests.Application.Standards.Commands
{
    [TestFixture]
    public class UpdateApprovedByRegulatorCommandTests
    {
        [Test, AutoData]
        public void WhenBuildingPatchOperations_ThenIncludesApprovedByRegulator(UpdateApprovedByRegulatorCommand command)
        {
            var operations = command.GetPatchOperations();

            using (new AssertionScope())
            {
                operations.Should().ContainSingle();
                operations.Single().Path.Should().Be("IsApprovedByRegulator");
                operations.Single().Op.Should().Be("replace");
                operations.Single().Value.Should().Be(command.IsApprovedByRegulator);
            }
        }
    }
}
