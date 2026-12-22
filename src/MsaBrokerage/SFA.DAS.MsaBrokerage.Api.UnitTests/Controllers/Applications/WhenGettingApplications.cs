using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SFA.DAS.MsaBrokerage.Api.Controllers;
using SFA.DAS.MsaBrokerage.Api.Models;
using SFA.DAS.MsaBrokerage.Configuration;
using SFA.DAS.Testing.AutoFixture;
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplications;

namespace SFA.DAS.MsaBrokerage.Api.UnitTests.Controllers.Applications;

public class WhenGettingApplications
{
    private Mock<IMediator> _mediator;
    private MsaBrokerageConfiguration _configuration;
    private ApplicationsController _controller;

    [SetUp]
    public void SetUp()
    {
        _mediator = new Mock<IMediator>();
        _configuration = new MsaBrokerageConfiguration { DefaultPageSize = 50, MaxPageSize = 500 };
        _controller = new ApplicationsController(_mediator.Object, _configuration, Mock.Of<ILogger<ApplicationsController>>());
    }

    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Sent_And_The_Applications_Are_Returned_As_A_List(
        DateTime appliedFromDate,
        GetApplicationsQueryResult queryResult)
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.Is<GetApplicationsQuery>(q =>
                q.AddedFromDate == appliedFromDate &&
                q.PageNumber == 3 &&
                q.PageSize == 20), It.IsAny<CancellationToken>()))
            .ReturnsAsync(queryResult);

        // Act
        var actual = await _controller.GetApplications(3, 20, appliedFromDate) as ObjectResult;

        // Assert
        actual.Should().NotBeNull();
        actual.StatusCode.Should().Be((int)HttpStatusCode.OK);
        actual.Value.Should().BeEquivalentTo(queryResult.Applications.Select(a => (ApplicationResponse)a).ToList());
    }

    [Test]
    public async Task Then_An_Empty_List_Is_Returned_When_There_Are_No_More_Pages()
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.IsAny<GetApplicationsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetApplicationsQueryResult());

        // Act
        var actual = await _controller.GetApplications(99) as ObjectResult;

        // Assert
        actual.Should().NotBeNull();
        actual.StatusCode.Should().Be((int)HttpStatusCode.OK);
        actual.Value.Should().BeAssignableTo<List<ApplicationResponse>>().Which.Should().BeEmpty();
    }

    [TestCase(0, 10)]
    [TestCase(1, 0)]
    [TestCase(1, 501)]
    public async Task Then_BadRequest_Is_Returned_For_Invalid_Paging(int page, int pageSize)
    {
        // Act
        var actual = await _controller.GetApplications(page, pageSize);

        // Assert
        actual.Should().BeOfType<BadRequestObjectResult>();
        _mediator.Verify(x => x.Send(It.IsAny<GetApplicationsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Then_InternalServerError_Is_Returned_If_An_Exception_Is_Thrown()
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.IsAny<GetApplicationsQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception());

        // Act
        var actual = await _controller.GetApplications() as ObjectResult;

        // Assert
        actual.Should().NotBeNull();
        actual.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);
        actual.Value.Should().BeOfType<ErrorResponse>();
    }
}
