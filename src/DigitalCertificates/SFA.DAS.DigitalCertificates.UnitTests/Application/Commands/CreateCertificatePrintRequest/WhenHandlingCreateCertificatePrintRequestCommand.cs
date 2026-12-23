using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit3;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.DigitalCertificates.Application.Commands.CreateCertificatePrintRequest;
using SFA.DAS.DigitalCertificates.InnerApi.Requests.Assessor;
using SFA.DAS.DigitalCertificates.InnerApi.Responses.Assessor;
using SFA.DAS.Notifications.Messages.Commands;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.DigitalCertificates.UnitTests.Application.Commands.CreateCertificatePrintRequest
{
    public class WhenHandlingCreateCertificatePrintRequestCommand
    {
        [Test, MoqAutoData]
        public async Task Then_PutWithResponseCode_Is_Called_When_Certificate_Is_Valid(
            CreateCertificatePrintRequestCommand command,
            [Frozen] Mock<IAssessorsApiClient<AssessorsApiConfiguration>> mockAssessorsApiClient,
            CreateCertificatePrintRequestCommandHandler handler)
        {
            // Arrange
            var certificate = new GetStandardCertificateResponse
            {
                LatestEPAOutcome = "Pass",
                Status = "Submitted",
                PrintRequestedAt = null
            };

            var getResponse = new ApiResponse<GetStandardCertificateResponse>(certificate, HttpStatusCode.OK, string.Empty);
            var putResponse = new ApiResponse<NullResponse>(null, HttpStatusCode.NoContent, string.Empty);

            mockAssessorsApiClient
                .Setup(c => c.GetWithResponseCode<GetStandardCertificateResponse>(
                    It.Is<GetStandardCertificateRequest>(r => r.Id == command.CertificateId)))
                .ReturnsAsync(getResponse);

            mockAssessorsApiClient
                .Setup(c => c.PutWithResponseCode<PutCertificatePrintRequestData, NullResponse>(
                    It.Is<PutCertificatePrintRequest>(r => r.PutUrl.Contains(command.CertificateId.ToString()))))
                .ReturnsAsync(putResponse);

            // Act / Assert
            Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);
            await act.Should().NotThrowAsync<Exception>();

            mockAssessorsApiClient.Verify(c =>
                c.PutWithResponseCode<PutCertificatePrintRequestData, NullResponse>(
                    It.Is<PutCertificatePrintRequest>(r => r.PutUrl.Contains(command.CertificateId.ToString()))),
                Times.Once);
        }

        [Test, MoqAutoData]
        public async Task Then_ArgumentException_Thrown_When_Certificate_Not_Found(
            CreateCertificatePrintRequestCommand command,
            [Frozen] Mock<IAssessorsApiClient<AssessorsApiConfiguration>> mockAssessorsApiClient,
            CreateCertificatePrintRequestCommandHandler handler)
        {
            // Arrange
            var getResponse = new ApiResponse<GetStandardCertificateResponse>(null, HttpStatusCode.NotFound, string.Empty);

            mockAssessorsApiClient
                .Setup(c => c.GetWithResponseCode<GetStandardCertificateResponse>(
                    It.IsAny<GetStandardCertificateRequest>()))
                .ReturnsAsync(getResponse);

            // Act
            Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

            // Assert
            await act.Should().ThrowAsync<ArgumentException>()
                .WithMessage("Certificate not found");
        }

        [Test, MoqAutoData]
        public async Task Then_ConflictException_Thrown_And_Email_Not_Sent_When_Print_Request_Conflicts(
            CreateCertificatePrintRequestCommand command,
            [Frozen] Mock<IAssessorsApiClient<AssessorsApiConfiguration>> mockAssessorsApiClient,
            [Frozen] Mock<INotificationService> mockNotificationService,
            CreateCertificatePrintRequestCommandHandler handler)
        {
            // Arrange
            var certificate = new GetStandardCertificateResponse
            {
                LatestEPAOutcome = "Pass",
                Status = "PrintRequested",
                PrintRequestedAt = DateTime.UtcNow
            };

            var getResponse = new ApiResponse<GetStandardCertificateResponse>(certificate, HttpStatusCode.OK, string.Empty);
            var putResponse = new ApiResponse<NullResponse>(null, HttpStatusCode.Conflict, string.Empty);

            mockAssessorsApiClient
                .Setup(c => c.GetWithResponseCode<GetStandardCertificateResponse>(
                    It.IsAny<GetStandardCertificateRequest>()))
                .ReturnsAsync(getResponse);

            mockAssessorsApiClient
                .Setup(c => c.PutWithResponseCode<PutCertificatePrintRequestData, NullResponse>(
                    It.IsAny<PutCertificatePrintRequest>()))
                .ReturnsAsync(putResponse);

            // Act
            Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

            // Assert
            await act.Should().ThrowAsync<ConflictException>();
            mockAssessorsApiClient.Verify(c =>
                c.PutWithResponseCode<PutCertificatePrintRequestData, NullResponse>(
                    It.IsAny<PutCertificatePrintRequest>()),
                Times.Once);
            mockNotificationService.Verify(n => n.Send(It.IsAny<SendEmailCommand>()), Times.Never);
        }

        [Test, MoqAutoData]
        public async Task Then_ArgumentException_Thrown_And_Email_Not_Sent_When_Print_Request_Is_Invalid(
            CreateCertificatePrintRequestCommand command,
            [Frozen] Mock<IAssessorsApiClient<AssessorsApiConfiguration>> mockAssessorsApiClient,
            [Frozen] Mock<INotificationService> mockNotificationService,
            CreateCertificatePrintRequestCommandHandler handler)
        {
            // Arrange
            var certificate = new GetStandardCertificateResponse
            {
                LatestEPAOutcome = "Pass",
                Status = "Submitted",
                PrintRequestedAt = null
            };

            var getResponse = new ApiResponse<GetStandardCertificateResponse>(certificate, HttpStatusCode.OK, string.Empty);
            var putResponse = new ApiResponse<NullResponse>(null, HttpStatusCode.BadRequest, string.Empty);

            mockAssessorsApiClient
                .Setup(c => c.GetWithResponseCode<GetStandardCertificateResponse>(
                    It.IsAny<GetStandardCertificateRequest>()))
                .ReturnsAsync(getResponse);

            mockAssessorsApiClient
                .Setup(c => c.PutWithResponseCode<PutCertificatePrintRequestData, NullResponse>(
                    It.IsAny<PutCertificatePrintRequest>()))
                .ReturnsAsync(putResponse);

            // Act
            Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

            // Assert
            await act.Should().ThrowAsync<ArgumentException>()
                .WithMessage("Invalid print request");
            mockNotificationService.Verify(n => n.Send(It.IsAny<SendEmailCommand>()), Times.Never);
        }

        [Test, MoqAutoData]
        public async Task Then_Email_Is_Sent_On_Success(
            CreateCertificatePrintRequestCommand command,
            [Frozen] Mock<IAssessorsApiClient<AssessorsApiConfiguration>> mockAssessorsApiClient,
            [Frozen] Mock<INotificationService> mockNotificationService,
            CreateCertificatePrintRequestCommandHandler handler)
        {
            // Arrange
            var certificate = new GetStandardCertificateResponse
            {
                LatestEPAOutcome = "Pass",
                Status = "Submitted",
                PrintRequestedAt = null
            };

            var getResponse = new ApiResponse<GetStandardCertificateResponse>(certificate, HttpStatusCode.OK, string.Empty);
            var putResponse = new ApiResponse<NullResponse>(null, HttpStatusCode.NoContent, string.Empty);

            mockAssessorsApiClient
                .Setup(c => c.GetWithResponseCode<GetStandardCertificateResponse>(
                    It.IsAny<GetStandardCertificateRequest>()))
                .ReturnsAsync(getResponse);

            mockAssessorsApiClient
                .Setup(c => c.PutWithResponseCode<PutCertificatePrintRequestData, NullResponse>(
                    It.IsAny<PutCertificatePrintRequest>()))
                .ReturnsAsync(putResponse);

            // Act
            await handler.Handle(command, CancellationToken.None);

            // Assert
            mockNotificationService.Verify(n => n.Send(It.IsAny<SendEmailCommand>()), Times.Once);
        }
    }
}
