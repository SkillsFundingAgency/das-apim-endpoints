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
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicant;
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicantAddresses;
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicantApplications;
using SFA.DAS.MsaBrokerage.Models;

namespace SFA.DAS.MsaBrokerage.Api.UnitTests.Controllers.Applicants;

public class WhenGettingApplicant
{
    private Mock<IMediator> _mediator;
    private ApplicantsController _controller;

    [SetUp]
    public void SetUp()
    {
        _mediator = new Mock<IMediator>();
        _controller = new ApplicantsController(_mediator.Object, new MsaBrokerageConfiguration(), Mock.Of<ILogger<ApplicantsController>>());
    }

    [Test, MoqAutoData]
    public async Task Then_The_Applicant_Is_Returned(Guid applicantId, GetApplicantQueryResult queryResult)
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.Is<GetApplicantQuery>(q => q.ApplicantId == applicantId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(queryResult);

        // Act
        var actual = await _controller.GetApplicant(applicantId.ToString()) as ObjectResult;

        // Assert
        actual.Should().NotBeNull();
        actual.StatusCode.Should().Be((int)HttpStatusCode.OK);
        actual.Value.Should().BeEquivalentTo(ApplicantResponse.From(queryResult.Applicant));
    }

    [Test, MoqAutoData]
    public async Task Then_NotFound_Is_Returned_When_There_Is_No_Applicant(Guid applicantId)
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.IsAny<GetApplicantQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetApplicantQueryResult)null);

        // Act
        var actual = await _controller.GetApplicant(applicantId.ToString());

        // Assert
        actual.Should().BeOfType<NotFoundResult>();
    }

    [TestCase("not-a-guid")]
    [TestCase("1234-1234")]
    public async Task Then_BadRequest_Is_Returned_When_The_Id_Is_Not_Valid(string applicantId)
    {
        // Act
        var applicant = await _controller.GetApplicant(applicantId);
        var addresses = await _controller.GetApplicantAddresses(applicantId);
        var applications = await _controller.GetApplicantApplications(applicantId);

        // Assert
        applicant.Should().BeOfType<BadRequestObjectResult>();
        addresses.Should().BeOfType<BadRequestObjectResult>();
        applications.Should().BeOfType<BadRequestObjectResult>();
    }

    [Test, MoqAutoData]
    public async Task Then_InternalServerError_Is_Returned_If_An_Exception_Is_Thrown(Guid applicantId)
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.IsAny<GetApplicantQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception());

        // Act
        var actual = await _controller.GetApplicant(applicantId.ToString()) as ObjectResult;

        // Assert
        actual.Should().NotBeNull();
        actual.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);
        actual.Value.Should().BeOfType<ErrorResponse>();
    }

    [Test, MoqAutoData]
    public async Task Then_The_Addresses_Are_Returned(Guid applicantId, Address address)
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.Is<GetApplicantAddressesQuery>(q => q.ApplicantId == applicantId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetApplicantAddressesQueryResult { Addresses = [address] });

        // Act
        var actual = await _controller.GetApplicantAddresses(applicantId.ToString()) as ObjectResult;

        // Assert
        actual.Should().NotBeNull();
        actual.Value.Should().BeEquivalentTo(new List<AddressResponse> { address });
    }

    [Test, MoqAutoData]
    public async Task Then_NotFound_Is_Returned_When_There_Are_No_Addresses(Guid applicantId)
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.IsAny<GetApplicantAddressesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetApplicantAddressesQueryResult());

        // Act
        var actual = await _controller.GetApplicantAddresses(applicantId.ToString());

        // Assert
        actual.Should().BeOfType<NotFoundResult>();
    }

    [Test, MoqAutoData]
    public async Task Then_The_Applicant_Applications_Are_Returned_As_A_List(Guid applicantId, GetApplicantApplicationsQueryResult queryResult)
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.Is<GetApplicantApplicationsQuery>(q => q.ApplicantId == applicantId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(queryResult);

        // Act
        var actual = await _controller.GetApplicantApplications(applicantId.ToString()) as ObjectResult;

        // Assert
        actual.Should().NotBeNull();
        actual.Value.Should().BeEquivalentTo(queryResult.Applications.Select(a => (ApplicationResponse)a).ToList());
    }

    [Test, MoqAutoData]
    public async Task Then_NotFound_Is_Returned_When_There_Are_No_Applications(Guid applicantId)
    {
        // Arrange
        _mediator
            .Setup(x => x.Send(It.IsAny<GetApplicantApplicationsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetApplicantApplicationsQueryResult { ApplicantId = applicantId });

        // Act
        var actual = await _controller.GetApplicantApplications(applicantId.ToString());

        // Assert
        actual.Should().BeOfType<NotFoundResult>();
    }
}
