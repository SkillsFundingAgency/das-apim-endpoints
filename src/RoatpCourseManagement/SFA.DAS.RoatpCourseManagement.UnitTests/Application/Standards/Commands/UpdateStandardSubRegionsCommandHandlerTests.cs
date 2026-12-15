using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.CourseManagement.Application.Standards.Commands.UpdateStandardSubRegions;
using SFA.DAS.Roatp.CourseManagement.InnerApi.Requests;
using SFA.DAS.RoatpCourseManagement.Application.Locations.Queries.GetAllProviderLocations;
using SFA.DAS.RoatpCourseManagement.Infrastructure;
using SFA.DAS.RoatpCourseManagement.InnerApi.Models;
using SFA.DAS.RoatpCourseManagement.InnerApi.Models.DeleteProviderCourseLocations;
using SFA.DAS.RoatpCourseManagement.InnerApi.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;

using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.RoatpCourseManagement.UnitTests.Application.Standards.Commands
{
    [TestFixture]
    public class UpdateStandardSubRegionsCommandHandlerTests
    {
        [Test, MoqAutoData]
        public async Task WhenUpdatingStandardSubRegions_ThenUpdatesLocations(
            [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> apiClientMock,
            [Frozen] Mock<IRoatpCMApiRestClient> roatpCmApiRestClientMock,
            UpdateStandardSubRegionsCommandHandler sut,
            UpdateStandardSubRegionsCommand command,
            List<ProviderLocationModel> apiResponse,
            CancellationToken cancellationToken)
        {
            apiClientMock.Setup(a => a.Get<List<ProviderLocationModel>>(It.IsAny<GetAllProviderLocationsQuery>())).ReturnsAsync(apiResponse);
            apiClientMock.Setup(a => a.PostWithResponseCode<ProviderLocationsBulkInsertRequest>(It.IsAny<ProviderLocationsBulkInsertRequest>(), false)).ReturnsAsync(new ApiResponse<ProviderLocationsBulkInsertRequest>(null, System.Net.HttpStatusCode.OK, null));
            apiClientMock.Setup(a => a.PostWithResponseCode<ProviderCourseLocationBulkInsertRequest>(It.IsAny<ProviderCourseLocationBulkInsertRequest>(), false)).ReturnsAsync(new ApiResponse<ProviderCourseLocationBulkInsertRequest>(null, System.Net.HttpStatusCode.OK, null));
            roatpCmApiRestClientMock
                .Setup(client => client.BulkDeleteProviderCourseLocations(command.Ukprn, command.LarsCode, DeleteProviderCourseLocationOption.DeleteEmployerLocations, command.UserId, command.UserDisplayName, cancellationToken))
                .ReturnsAsync(CreateResponse());
            roatpCmApiRestClientMock
                .Setup(client => client.CleanUpProviderLocations(command.Ukprn, command.UserId, command.UserDisplayName, cancellationToken))
                .ReturnsAsync(CreateResponse());

            var result = await sut.Handle(command, cancellationToken);

            using (new AssertionScope())
            {
                apiClientMock.Verify(a => a.Get<List<ProviderLocationModel>>(It.IsAny<GetAllProviderLocationsQuery>()), Times.Once);
                apiClientMock.Verify(a => a.PostWithResponseCode<ProviderLocationsBulkInsertRequest>(It.IsAny<ProviderLocationsBulkInsertRequest>(), false), Times.Once);
                roatpCmApiRestClientMock.Verify(client => client.BulkDeleteProviderCourseLocations(
                    command.Ukprn,
                    command.LarsCode,
                    DeleteProviderCourseLocationOption.DeleteEmployerLocations,
                    command.UserId,
                    command.UserDisplayName,
                    cancellationToken), Times.Once);
                apiClientMock.Verify(a => a.PostWithResponseCode<ProviderCourseLocationBulkInsertRequest>(It.IsAny<ProviderCourseLocationBulkInsertRequest>(), false), Times.Once);
                roatpCmApiRestClientMock.Verify(client => client.CleanUpProviderLocations(
                    command.Ukprn,
                    command.UserId,
                    command.UserDisplayName,
                    cancellationToken), Times.Once);
                result.Should().Be(System.Net.HttpStatusCode.NoContent);
            }
        }

        [Test, MoqAutoData]
        public void WhenUpdatingStandardSubRegions_AndProviderLocationsCannotBeLoaded_ThenThrows(
           [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> apiClientMock,
           UpdateStandardSubRegionsCommandHandler sut,
           UpdateStandardSubRegionsCommand command,
           HttpRequestContentException expectedException,
           CancellationToken cancellationToken)
        {
            apiClientMock.Setup(a => a.Get<List<ProviderLocationModel>>(It.IsAny<GetAllProviderLocationsQuery>())).Throws(expectedException);

            using (new AssertionScope())
            {
                var actualException = Assert.ThrowsAsync<HttpRequestContentException>(() => sut.Handle(command, cancellationToken));
                actualException.Should().Be(expectedException);
            }
        }

        private static HttpResponseMessage CreateResponse()
        {
            return new HttpResponseMessage(System.Net.HttpStatusCode.NoContent);
        }
    }
}
