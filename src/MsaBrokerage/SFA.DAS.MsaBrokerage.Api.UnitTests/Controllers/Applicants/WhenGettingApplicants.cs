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
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicants;

namespace SFA.DAS.MsaBrokerage.Api.UnitTests.Controllers.Applicants;

public class WhenGettingApplicants
{
    private Mock<IMediator> _mediator;
    private MsaBrokerageConfiguration _configuration;
    private ApplicantsController _controller;

    [SetUp]
    public void SetUp()
    {
        _mediator = new Mock<IMediator>();
        _configuration = new MsaBrokerageConfiguration { DefaultPageSize = 50, MaxPageSize = 500 };
        _controller = new ApplicantsController(_mediator.Object, _configuration, Mock.Of<ILogger<ApplicantsController>>());
    }

    [Test, MoqAutoData]
    public async Task Then_The_Query_Is_Sent_And_The_Applicants_Are_Returned(
        DateTime addedFrom,
        GetApplicantsQueryResult queryResult)
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.Is<GetApplicantsQuery>(q =>
                q.AddedFromDate == addedFrom &&
                q.PageNumber == 2 &&
                q.PageSize == 25), It.IsAny<CancellationToken>()))
            .ReturnsAsync(queryResult);

        // Act
        var actual = await _controller.GetApplicants(2, 25, addedFrom) as ObjectResult;

        // Assert
        actual.Should().NotBeNull();
        actual.StatusCode.Should().Be((int)HttpStatusCode.OK);
        actual.Value.Should().BeEquivalentTo(GetApplicantsResponse.From(queryResult));
    }

    [Test, MoqAutoData]
    public async Task Then_The_Default_Page_Size_Is_Used_When_None_Is_Supplied(GetApplicantsQueryResult queryResult)
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.IsAny<GetApplicantsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(queryResult);

        // Act
        await _controller.GetApplicants();

        // Assert
        _mediator.Verify(x => x.Send(It.Is<GetApplicantsQuery>(q =>
            q.AddedFromDate == null &&
            q.PageNumber == 1 &&
            q.PageSize == _configuration.DefaultPageSize), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestCase(0, 10)]
    [TestCase(-1, 10)]
    [TestCase(int.MaxValue, 10)]
    [TestCase(1, 0)]
    [TestCase(1, 501)]
    public async Task Then_BadRequest_Is_Returned_For_Invalid_Paging(int page, int pageSize)
    {
        // Act
        var actual = await _controller.GetApplicants(page, pageSize);

        // Assert
        actual.Should().BeOfType<BadRequestObjectResult>();
        _mediator.Verify(x => x.Send(It.IsAny<GetApplicantsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Then_InternalServerError_Is_Returned_With_An_Error_Body_If_An_Exception_Is_Thrown()
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.IsAny<GetApplicantsQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception());

        // Act
        var actual = await _controller.GetApplicants() as ObjectResult;

        // Assert
        actual.Should().NotBeNull();
        actual.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);
        actual.Value.Should().BeOfType<ErrorResponse>().Which.Code.Should().Be(500);
    }
}
