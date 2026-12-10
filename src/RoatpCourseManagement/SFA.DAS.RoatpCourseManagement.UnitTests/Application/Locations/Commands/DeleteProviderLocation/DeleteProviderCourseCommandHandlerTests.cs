using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using Moq;
using NUnit.Framework;
using SFA.DAS.RoatpCourseManagement.Application.Locations.Commands.DeleteProviderLocation;
using SFA.DAS.RoatpCourseManagement.Infrastructure;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.RoatpCourseManagement.UnitTests.Application.Locations.Commands.DeleteProviderLocation
{
    [TestFixture]
    public class DeleteProviderLocationCommandHandlerTests
    {
        [Test, MoqAutoData]
        public async Task WhenDeletingProviderLocation_ThenSendsUserDetailsAsHeaders(
            [Frozen] Mock<IRoatpCMApiRestClient> apiClientMock,
            DeleteProviderLocationCommandHandler sut,
            DeleteProviderLocationCommand command)
        {
            apiClientMock
                .Setup(client => client.DeleteProviderLocation(command.Ukprn, command.Id, command.UserId, command.UserDisplayName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateResponse(HttpStatusCode.NoContent));

            var response = await sut.Handle(command, CancellationToken.None);

            using (new AssertionScope())
            {
                response.StatusCode.Should().Be(HttpStatusCode.NoContent);
                apiClientMock.Verify(client => client.DeleteProviderLocation(
                    command.Ukprn,
                    command.Id,
                    command.UserId,
                    command.UserDisplayName,
                    CancellationToken.None), Times.Once);
            }
        }

        [Test, MoqAutoData]
        public async Task WhenDeletingProviderLocation_AndApiReturnsNotFound_ThenReturnsNotFound(
            [Frozen] Mock<IRoatpCMApiRestClient> apiClientMock,
            DeleteProviderLocationCommandHandler sut,
            DeleteProviderLocationCommand command)
        {
            apiClientMock
                .Setup(client => client.DeleteProviderLocation(command.Ukprn, command.Id, command.UserId, command.UserDisplayName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateResponse(HttpStatusCode.NotFound));

            var response = await sut.Handle(command, CancellationToken.None);

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        private static HttpResponseMessage CreateResponse(HttpStatusCode statusCode)
        {
            return new HttpResponseMessage(statusCode);
        }
    }
}
