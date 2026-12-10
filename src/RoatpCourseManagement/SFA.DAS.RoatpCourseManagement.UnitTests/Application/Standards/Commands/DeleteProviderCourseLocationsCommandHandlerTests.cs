using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using Moq;
using NUnit.Framework;
using SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.DeleteProviderCourseLocation;
using SFA.DAS.RoatpCourseManagement.Infrastructure;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.RoatpCourseManagement.UnitTests.Application.Standards.Commands
{
    [TestFixture]
    public class DeleteProviderCourseLocationsCommandHandlerTests
    {
        [Test, MoqAutoData]
        public async Task WhenDeletingProviderCourseLocation_ThenSendsUserDetailsAsHeaders(
            [Frozen] Mock<IRoatpCMApiRestClient> apiClientMock,
            DeleteProviderCourseLocationsCommandHandler sut,
            DeleteProviderCourseLocationCommand command)
        {
            apiClientMock
                .Setup(client => client.DeleteProviderCourseLocation(command.Ukprn, command.LarsCode, command.Id, command.UserId, command.UserDisplayName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateResponse(true));

            await sut.Handle(command, CancellationToken.None);

            apiClientMock.Verify(client => client.DeleteProviderCourseLocation(
                command.Ukprn,
                command.LarsCode,
                command.Id,
                command.UserId,
                command.UserDisplayName,
                CancellationToken.None), Times.Once);
        }

        [Test, MoqAutoData]
        public async Task WhenDeletingProviderCourseLocation_AndApiReturnsError_ThenThrowsHttpRequestException(
            [Frozen] Mock<IRoatpCMApiRestClient> apiClientMock,
            DeleteProviderCourseLocationsCommandHandler sut,
            DeleteProviderCourseLocationCommand command)
        {
            apiClientMock
                .Setup(client => client.DeleteProviderCourseLocation(command.Ukprn, command.LarsCode, command.Id, command.UserId, command.UserDisplayName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateResponse(false, HttpStatusCode.InternalServerError));

            Func<Task> action = () => sut.Handle(command, CancellationToken.None);

            using (new AssertionScope())
            {
                await action.Should().ThrowAsync<HttpRequestException>();
                apiClientMock.Verify(client => client.DeleteProviderCourseLocation(
                    command.Ukprn,
                    command.LarsCode,
                    command.Id,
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
