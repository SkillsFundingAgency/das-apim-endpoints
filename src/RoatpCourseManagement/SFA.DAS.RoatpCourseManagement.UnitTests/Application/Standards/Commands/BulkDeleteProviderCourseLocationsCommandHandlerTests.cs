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
using SFA.DAS.RoatpCourseManagement.Application.Standards.Commands.BulkDeleteProviderCourseLocations;
using SFA.DAS.RoatpCourseManagement.Infrastructure;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.RoatpCourseManagement.UnitTests.Application.Standards.Commands
{
    [TestFixture]
    public class BulkDeleteProviderCourseLocationsCommandHandlerTests
    {
        [Test, MoqAutoData]
        public async Task WhenBulkDeletingProviderCourseLocations_ThenSendsUserDetailsAsHeaders(
            [Frozen] Mock<IRoatpCMApiRestClient> apiClientMock,
            BulkDeleteProviderCourseLocationsCommandHandler sut,
            BulkDeleteProviderCourseLocationsCommand command)
        {
            apiClientMock
                .Setup(client => client.BulkDeleteProviderCourseLocations(command.Ukprn, command.LarsCode, command.DeleteProviderCourseLocationOption, command.UserId, command.UserDisplayName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateResponse(true));

            await sut.Handle(command, CancellationToken.None);

            apiClientMock.Verify(client => client.BulkDeleteProviderCourseLocations(
                command.Ukprn,
                command.LarsCode,
                command.DeleteProviderCourseLocationOption,
                command.UserId,
                command.UserDisplayName,
                CancellationToken.None), Times.Once);
        }

        [Test, MoqAutoData]
        public async Task WhenBulkDeletingProviderCourseLocations_AndApiReturnsError_ThenThrowsHttpRequestException(
            [Frozen] Mock<IRoatpCMApiRestClient> apiClientMock,
            BulkDeleteProviderCourseLocationsCommandHandler sut,
            BulkDeleteProviderCourseLocationsCommand command)
        {
            apiClientMock
                .Setup(client => client.BulkDeleteProviderCourseLocations(command.Ukprn, command.LarsCode, command.DeleteProviderCourseLocationOption, command.UserId, command.UserDisplayName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateResponse(false, HttpStatusCode.InternalServerError));

            Func<Task> action = () => sut.Handle(command, CancellationToken.None);

            using (new AssertionScope())
            {
                await action.Should().ThrowAsync<HttpRequestException>();
                apiClientMock.Verify(client => client.BulkDeleteProviderCourseLocations(
                    command.Ukprn,
                    command.LarsCode,
                    command.DeleteProviderCourseLocationOption,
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
