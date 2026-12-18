using System.Linq;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using NUnit.Framework;
using SFA.DAS.RoatpProviderModeration.Application.Provider.Commands.UpdateProviderDescription;

namespace SFA.DAS.RoatpProviderModeration.Application.UnitTests.Providers.Commands;

[TestFixture]
public class UpdateProviderDescriptionCommandTests
{
    [Test, AutoData]
    public void WhenBuildingPatchOperations_ThenIncludesMarketingInfo(UpdateProviderDescriptionCommand command)
    {
        var operations = command.GetPatchOperations();

        using (new AssertionScope())
        {
            operations.Should().ContainSingle();
            operations.Single().Path.Should().Be("MarketingInfo");
            operations.Single().Op.Should().Be("replace");
            operations.Single().Value.Should().Be(command.ProviderDescription);
        }
    }

    [Test]
    public void WhenBuildingPatchOperations_AndDescriptionIsNull_ThenIncludesNoOperations()
    {
        var command = new UpdateProviderDescriptionCommand();

        command.GetPatchOperations().Should().BeEmpty();
    }
}
