using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using SFA.DAS.RoatpProviderModeration.Api.Controllers;
using SFA.DAS.RoatpProviderModeration.Application.Provider.Commands.UpdateProviderDescription;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.RoatpProviderModeration.Api.UnitTests.Controllers.ProvidersControllerTests;

[TestFixture]
public class UpdateProviderDescriptionTests
{
    [Test, MoqAutoData]
    public async Task UpdateProviderDescription_Success_ReturnsNoContent(
        [Frozen] Mock<IMediator> mediator,
        [Greedy] ProvidersController sut,
        int ukprn, 
        UpdateProviderDescriptionCommand command)
    {
        mediator.Setup(m => m.Send(
                It.Is<UpdateProviderDescriptionCommand>(c => c.Ukprn == ukprn),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await sut.UpdateProviderDescription(ukprn, command);

        (result as NoContentResult).Should().NotBeNull();
    }
}
