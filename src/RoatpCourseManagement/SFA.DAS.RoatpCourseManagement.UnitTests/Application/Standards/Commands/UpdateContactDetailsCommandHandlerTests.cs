using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using Moq;
using NUnit.Framework;
using SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.UpdateContactDetails;
using SFA.DAS.RoatpCourseManagement.Infrastructure;
using SFA.DAS.RoatpCourseManagement.InnerApi.Requests;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.RoatpCourseManagement.UnitTests.Application.Standards.Commands
{
    [TestFixture]
    public class UpdateContactDetailsCommandHandlerTests
    {
        [Test, MoqAutoData]
        public async Task WhenUpdatingContactDetails_ThenInvokesApiClient(
            [Frozen] Mock<IRoatpCMApiRestClient> apiClientMock,
            UpdateContactDetailsCommandHandler sut,
            UpdateContactDetailsCommand command)
        {
            apiClientMock
                .Setup(client => client.PatchProviderCourse(
                    command.Ukprn,
                    command.LarsCode,
                    It.IsAny<List<PatchOperation>>(),
                    command.UserId,
                    command.UserDisplayName,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateResponse(true));

            await sut.Handle(command, CancellationToken.None);

            apiClientMock.Verify(client => client.PatchProviderCourse(
                command.Ukprn,
                command.LarsCode,
                It.Is<List<PatchOperation>>(operations =>
                    operations.Count == 3
                    && operations.Single(operation => operation.Path == "ContactUsEmail").Value.Equals(command.ContactUsEmail)
                    && operations.Single(operation => operation.Path == "ContactUsPhoneNumber").Value.Equals(command.ContactUsPhoneNumber)
                    && operations.Single(operation => operation.Path == "StandardInfoUrl").Value.Equals(command.StandardInfoUrl)),
                command.UserId,
                command.UserDisplayName,
                CancellationToken.None), Times.Once);
        }

        [Test, MoqAutoData]
        public async Task WhenUpdatingContactDetails_AndApiReturnsError_ThenThrowsHttpRequestException(
            [Frozen] Mock<IRoatpCMApiRestClient> apiClientMock,
            UpdateContactDetailsCommandHandler sut,
            UpdateContactDetailsCommand command)
        {
            apiClientMock
                .Setup(client => client.PatchProviderCourse(
                    command.Ukprn,
                    command.LarsCode,
                    It.IsAny<List<PatchOperation>>(),
                    command.UserId,
                    command.UserDisplayName,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateResponse(false, HttpStatusCode.InternalServerError));

            Func<Task> action = () => sut.Handle(command, CancellationToken.None);

            using (new AssertionScope())
            {
                await action.Should().ThrowAsync<HttpRequestException>();
                apiClientMock.Verify(client => client.PatchProviderCourse(
                    command.Ukprn,
                    command.LarsCode,
                    It.IsAny<List<PatchOperation>>(),
                    command.UserId,
                    command.UserDisplayName,
                    CancellationToken.None), Times.Once);
            }
        }

        private static HttpResponseMessage CreateResponse(bool isSuccess, HttpStatusCode statusCode = HttpStatusCode.NoContent)
        {
            return new HttpResponseMessage(isSuccess ? HttpStatusCode.NoContent : statusCode);
        }
    }
}
