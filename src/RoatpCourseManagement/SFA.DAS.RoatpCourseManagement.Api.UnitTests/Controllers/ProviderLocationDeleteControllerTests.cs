using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.RoatpCourseManagement.Api.Controllers;
using SFA.DAS.RoatpCourseManagement.Application.Locations.Commands.DeleteProviderLocation;
using SFA.DAS.RoatpCourseManagement.Infrastructure;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.RoatpCourseManagement.Api.UnitTests.Controllers;

[TestFixture]
public class ProviderLocationDeleteControllerTests
{
    [Test]
    public void WhenDeletingProviderLocation_ThenReadsUserDetailsFromHeaders()
    {
        MethodInfo method = typeof(ProviderLocationDeleteController).GetMethod(nameof(ProviderLocationDeleteController.DeleteProviderLocation));
        ParameterInfo[] parameters = method.GetParameters();

        ParameterInfo userId = parameters.Single(parameter => parameter.Name == "userId");
        ParameterInfo userDisplayName = parameters.Single(parameter => parameter.Name == "userDisplayName");

        using (new AssertionScope())
        {
            userId.GetCustomAttribute<FromHeaderAttribute>().Name.Should().Be(Constants.UserIdHeader);
            userId.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
            userId.GetCustomAttribute<FromQueryAttribute>().Should().BeNull();
            userDisplayName.GetCustomAttribute<FromHeaderAttribute>().Name.Should().Be(Constants.UserDisplayNameHeader);
            userDisplayName.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
            userDisplayName.GetCustomAttribute<FromQueryAttribute>().Should().BeNull();
        }
    }

    [Test, MoqAutoData]
    public async Task WhenDeletingProviderLocation_ThenSendsCommand(
        [Frozen] Mock<IMediator> mediatorMock,
        [Greedy] ProviderLocationDeleteController sut,
        int ukprn, Guid id, string userId, string userDisplayName)
    {
        var apiResponse = new ApiResponse<Unit>(new Unit(), HttpStatusCode.NoContent, "");

        mediatorMock.Setup(m => m.Send(It.Is<DeleteProviderLocationCommand>(c => c.Ukprn == ukprn
                && c.Id == id && c.UserId == userId
                && c.UserDisplayName == userDisplayName),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiResponse);

        var response = await sut.DeleteProviderLocation(ukprn, id, userId, userDisplayName);

        using (new AssertionScope())
        {
            mediatorMock.Verify(m => m.Send(It.Is<DeleteProviderLocationCommand>(c => c.Ukprn == ukprn
                && c.Id == id && c.UserId == userId
                && c.UserDisplayName == userDisplayName), It.IsAny<CancellationToken>()));
            response.Should().BeOfType<NoContentResult>();
        }
    }

    [Test, MoqAutoData]
    public async Task WhenDeletingProviderLocation_AndLocationIsNotFound_ThenReturnsNotFound(
        [Frozen] Mock<IMediator> mediatorMock,
        [Greedy] ProviderLocationDeleteController sut,
        int ukprn, Guid id, string userId, string userDisplayName)
    {
        var apiResponse = new ApiResponse<Unit>(new Unit(), HttpStatusCode.NotFound, "");

        mediatorMock.Setup(m => m.Send(It.Is<DeleteProviderLocationCommand>(c => c.Ukprn == ukprn
                    && c.Id == id && c.UserId == userId
                    && c.UserDisplayName == userDisplayName),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiResponse);

        var response = await sut.DeleteProviderLocation(ukprn, id, userId, userDisplayName);

        response.Should().BeOfType<NotFoundResult>();
    }

    [Test, MoqAutoData]
    public async Task WhenDeletingProviderLocation_AndInnerReturnsBadRequest_ThenReturnsBadRequest(
        [Frozen] Mock<IMediator> mediatorMock,
        [Greedy] ProviderLocationDeleteController sut,
        int ukprn, Guid id, string userId, string userDisplayName)
    {
        var apiResponse = new ApiResponse<Unit>(new Unit(), HttpStatusCode.BadRequest, "");

        mediatorMock.Setup(m => m.Send(It.Is<DeleteProviderLocationCommand>(c => c.Ukprn == ukprn
                    && c.Id == id && c.UserId == userId
                    && c.UserDisplayName == userDisplayName),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiResponse);

        var response = await sut.DeleteProviderLocation(ukprn, id, userId, userDisplayName);

        response.Should().BeOfType<BadRequestResult>();
    }
}
