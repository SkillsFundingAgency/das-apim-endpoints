using System.Net;
using AutoFixture.NUnit3;
using FluentAssertions;
using FluentAssertions.Execution;
using MediatR;
using Moq;
using SFA.DAS.AdminRoatp.Application.Commands.AddProviderRestrictedApprenticeship;
using SFA.DAS.AdminRoatp.Infrastructure;
using SFA.DAS.AdminRoatp.InnerApi.Models;
using SFA.DAS.AdminRoatp.InnerApi.Requests;
using SFA.DAS.AdminRoatp.InnerApi.Responses;
using SFA.DAS.Apim.Shared.Exceptions;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.AdminRoatp.UnitTests.Application.Commands.AddProviderRestrictedApprenticeship;

public class AddProviderRestrictedApprenticeshipCommandHandlerTests
{
    [Test, MoqAutoData]
    public async Task WhenDoesNotExistInProviderAllowedCourse_AndDoesNotProvideCourse_ThenAddsProviderAllowedCourseWithStartRestricted(
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> apiClientMock,
        [Greedy] AddProviderRestrictedApprenticeshipCommandHandler sut,
        AddProviderRestrictedApprenticeshipCommand command)
    {
        //Arrange
        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderAllowedCourseDetailsResponse>(It.IsAny<GetProviderAllowedCourseDetailsRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderAllowedCourseDetailsResponse>(new GetProviderAllowedCourseDetailsResponse(), HttpStatusCode.NoContent, ""));

        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderCourseResponse>(It.IsAny<GetProviderCourseRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderCourseResponse>(new GetProviderCourseResponse(), HttpStatusCode.BadRequest, ""));

        apiClientMock
            .Setup(x => x.PostWithResponseCode<Unit>(It.IsAny<AddProviderAllowedCourseRequest>()))
            .ReturnsAsync(new ApiResponse<Unit>(Unit.Value, HttpStatusCode.OK, string.Empty));

        // Act
        await sut.Handle(command, CancellationToken.None);

        // Assert
        apiClientMock.Verify(x => x.PostWithResponseCode<Unit>(
            It.Is<AddProviderAllowedCourseRequest>(r =>
                r.Ukprn == command.Ukprn &&
                r.LarsCode == command.LarsCode &&
                ((AddProviderAllowedCourseModel)r.Data).UserId == command.UserId &&
                ((AddProviderAllowedCourseModel)r.Data).UserDisplayName == command.UserDisplayName &&
                ((AddProviderAllowedCourseModel)r.Data).LastDateStarts == null &&
                ((AddProviderAllowedCourseModel)r.Data).IsStartRestricted)),
            Times.Once);
    }

    [Test, MoqAutoData]
    public async Task WhenDoesNotExistInProviderAllowedCourse_AndDoesProvideCourse_ThenAddsProviderAllowedCourseWithLastDateStarts(
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> apiClientMock,
        [Greedy] AddProviderRestrictedApprenticeshipCommandHandler sut,
        AddProviderRestrictedApprenticeshipCommand command)
    {
        //Arrange
        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderAllowedCourseDetailsResponse>(It.IsAny<GetProviderAllowedCourseDetailsRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderAllowedCourseDetailsResponse>(new GetProviderAllowedCourseDetailsResponse(), HttpStatusCode.NoContent, ""));

        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderCourseResponse>(It.IsAny<GetProviderCourseRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderCourseResponse>(new GetProviderCourseResponse(), HttpStatusCode.OK, ""));

        apiClientMock
            .Setup(x => x.PostWithResponseCode<Unit>(It.IsAny<AddProviderAllowedCourseRequest>()))
            .ReturnsAsync(new ApiResponse<Unit>(Unit.Value, HttpStatusCode.OK, string.Empty));

        // Act
        await sut.Handle(command, CancellationToken.None);

        // Assert
        apiClientMock.Verify(x => x.PostWithResponseCode<Unit>(
            It.Is<AddProviderAllowedCourseRequest>(r =>
                r.Ukprn == command.Ukprn &&
                r.LarsCode == command.LarsCode &&
                ((AddProviderAllowedCourseModel)r.Data).UserId == command.UserId &&
                ((AddProviderAllowedCourseModel)r.Data).UserDisplayName == command.UserDisplayName &&
                ((AddProviderAllowedCourseModel)r.Data).LastDateStarts == command.LastDateStarts &&
                !((AddProviderAllowedCourseModel)r.Data).IsStartRestricted)),
            Times.Once);
    }

    [Test, MoqAutoData]
    public async Task WhenExistInProviderAllowedCourse_AndCourseIsNotRestricted_AndDoesNotProvideCourse_ThenUpdatesProviderAllowedCourseWithStartRestrictedDate(
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> apiClientMock,
        [Greedy] AddProviderRestrictedApprenticeshipCommandHandler sut,
        AddProviderRestrictedApprenticeshipCommand command,
        GetProviderAllowedCourseDetailsResponse providerAllowedCourseDetailsResponse)
    {
        //Arrange
        providerAllowedCourseDetailsResponse.IsCourseRestricted = false;

        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderAllowedCourseDetailsResponse>(It.IsAny<GetProviderAllowedCourseDetailsRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderAllowedCourseDetailsResponse>(providerAllowedCourseDetailsResponse, HttpStatusCode.OK, ""));

        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderCourseResponse>(It.IsAny<GetProviderCourseRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderCourseResponse>(new GetProviderCourseResponse(), HttpStatusCode.BadRequest, ""));

        // Act
        await sut.Handle(command, CancellationToken.None);

        // Assert
        apiClientMock.Verify(x => x.Put<PutProviderAllowedCourseModel>(It.IsAny<PutProviderAllowedCourseRequest>()), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task WhenExistInProviderAllowedCourse_AndCourseIsRestricted_AndDoesNotProvideCourse_ThenDeletesRecordFromProviderAllowedCourse(
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> apiClientMock,
        [Frozen] Mock<IRoatpCMApiRestClient> roatpCmApiRestClientMock,
        [Greedy] AddProviderRestrictedApprenticeshipCommandHandler sut,
        AddProviderRestrictedApprenticeshipCommand command,
        GetProviderAllowedCourseDetailsResponse providerAllowedCourseDetailsResponse)
    {
        //Arrange
        providerAllowedCourseDetailsResponse.IsCourseRestricted = true;

        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderAllowedCourseDetailsResponse>(It.IsAny<GetProviderAllowedCourseDetailsRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderAllowedCourseDetailsResponse>(providerAllowedCourseDetailsResponse, HttpStatusCode.OK, ""));

        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderCourseResponse>(It.IsAny<GetProviderCourseRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderCourseResponse>(new GetProviderCourseResponse(), HttpStatusCode.BadRequest, ""));

        roatpCmApiRestClientMock
            .Setup(x => x.DeleteProviderAllowedCourse(command.Ukprn, command.LarsCode, command.UserId, command.UserDisplayName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateApiResponse(true));

        // Act
        await sut.Handle(command, CancellationToken.None);

        // Assert
        roatpCmApiRestClientMock.Verify(x => x.DeleteProviderAllowedCourse(
            command.Ukprn,
            command.LarsCode,
            command.UserId,
            command.UserDisplayName,
            CancellationToken.None),
            Times.Once);
    }

    [Test, MoqAutoData]
    public async Task WhenExistInProviderAllowedCourse_AndDoesProvideCourse_ThenUpdatesProviderAllowedCourseWithLastDateStarts(
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> apiClientMock,
        [Greedy] AddProviderRestrictedApprenticeshipCommandHandler sut,
        AddProviderRestrictedApprenticeshipCommand command,
        GetProviderAllowedCourseDetailsResponse providerAllowedCourseDetailsResponse)
    {
        //Arrange
        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderAllowedCourseDetailsResponse>(It.IsAny<GetProviderAllowedCourseDetailsRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderAllowedCourseDetailsResponse>(providerAllowedCourseDetailsResponse, HttpStatusCode.OK, ""));

        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderCourseResponse>(It.IsAny<GetProviderCourseRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderCourseResponse>(new GetProviderCourseResponse(), HttpStatusCode.OK, ""));

        // Act
        await sut.Handle(command, CancellationToken.None);

        // Assert
        apiClientMock.Verify(x => x.Put<PutProviderAllowedCourseModel>(
            It.Is<PutProviderAllowedCourseRequest>(request => request.Data!.LastDateStarts == command.LastDateStarts)),
            Times.Once);
    }

    [Test, MoqAutoData]
    public async Task WhenGetProviderAllowedCourseDetailsReturnsError_ThenShouldThrowApiResponseException(
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> apiClientMock,
        [Greedy] AddProviderRestrictedApprenticeshipCommandHandler sut,
        AddProviderRestrictedApprenticeshipCommand command)
    {
        //Arrange
        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderAllowedCourseDetailsResponse>(It.IsAny<GetProviderAllowedCourseDetailsRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderAllowedCourseDetailsResponse>(new GetProviderAllowedCourseDetailsResponse(), HttpStatusCode.InternalServerError, ""));

        // Act
        Func<Task> action = () => sut.Handle(command, CancellationToken.None);

        // Assert
        await action.Should().ThrowAsync<ApiResponseException>();
    }

    [Test, MoqAutoData]
    public async Task WhenAddProviderAllowedCourseReturnsError_ThenShouldThrowApiResponseException(
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> apiClientMock,
        [Greedy] AddProviderRestrictedApprenticeshipCommandHandler sut,
        AddProviderRestrictedApprenticeshipCommand command)
    {
        //Arrange
        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderAllowedCourseDetailsResponse>(It.IsAny<GetProviderAllowedCourseDetailsRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderAllowedCourseDetailsResponse>(new GetProviderAllowedCourseDetailsResponse(), HttpStatusCode.NoContent, ""));

        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderCourseResponse>(It.IsAny<GetProviderCourseRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderCourseResponse>(new GetProviderCourseResponse(), HttpStatusCode.BadRequest, ""));

        apiClientMock
            .Setup(x => x.PostWithResponseCode<Unit>(It.IsAny<AddProviderAllowedCourseRequest>()))
            .ReturnsAsync(new ApiResponse<Unit>(Unit.Value, HttpStatusCode.InternalServerError, string.Empty));

        // Act
        Func<Task> action = () => sut.Handle(command, CancellationToken.None);

        // Assert
        await action.Should().ThrowAsync<ApiResponseException>();
    }

    [Test, MoqAutoData]
    public async Task WhenDeletingProviderAllowedCourse_AndApiReturnsError_ThenThrowsApiException(
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> apiClientMock,
        [Frozen] Mock<IRoatpCMApiRestClient> roatpCmApiRestClientMock,
        [Greedy] AddProviderRestrictedApprenticeshipCommandHandler sut,
        AddProviderRestrictedApprenticeshipCommand command,
        GetProviderAllowedCourseDetailsResponse providerAllowedCourseDetailsResponse)
    {
        //Arrange
        providerAllowedCourseDetailsResponse.IsCourseRestricted = true;

        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderAllowedCourseDetailsResponse>(It.IsAny<GetProviderAllowedCourseDetailsRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderAllowedCourseDetailsResponse>(providerAllowedCourseDetailsResponse, HttpStatusCode.OK, ""));

        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderCourseResponse>(It.IsAny<GetProviderCourseRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderCourseResponse>(new GetProviderCourseResponse(), HttpStatusCode.BadRequest, ""));

        roatpCmApiRestClientMock
            .Setup(x => x.DeleteProviderAllowedCourse(command.Ukprn, command.LarsCode, command.UserId, command.UserDisplayName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateApiResponse(false, HttpStatusCode.InternalServerError));

        // Act
        Func<Task> action = () => sut.Handle(command, CancellationToken.None);

        // Assert
        using (new AssertionScope())
        {
            await action.Should().ThrowAsync<Refit.ApiException>();
            roatpCmApiRestClientMock.Verify(x => x.DeleteProviderAllowedCourse(
                command.Ukprn,
                command.LarsCode,
                command.UserId,
                command.UserDisplayName,
                CancellationToken.None),
                Times.Once);
        }
    }

    [Test, MoqAutoData]
    public async Task WhenGetProviderCourseReturnsError_ThenShouldThrowApiResponseException(
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> apiClientMock,
        [Greedy] AddProviderRestrictedApprenticeshipCommandHandler sut,
        AddProviderRestrictedApprenticeshipCommand command)
    {
        //Arrange
        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderAllowedCourseDetailsResponse>(It.IsAny<GetProviderAllowedCourseDetailsRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderAllowedCourseDetailsResponse>(new GetProviderAllowedCourseDetailsResponse(), HttpStatusCode.OK, ""));

        apiClientMock
            .Setup(x => x.GetWithResponseCode<GetProviderCourseResponse>(It.IsAny<GetProviderCourseRequest>()))
            .ReturnsAsync(new ApiResponse<GetProviderCourseResponse>(new GetProviderCourseResponse(), HttpStatusCode.InternalServerError, ""));

        // Act
        Func<Task> action = () => sut.Handle(command, CancellationToken.None);

        // Assert
        await action.Should().ThrowAsync<ApiResponseException>();
    }

    private static Refit.ApiResponse<object> CreateApiResponse(bool isSuccess, HttpStatusCode statusCode = HttpStatusCode.NoContent)
    {
        HttpRequestMessage request = new(HttpMethod.Delete, "https://localhost/");
        HttpResponseMessage httpResponse = new(isSuccess ? HttpStatusCode.NoContent : statusCode)
        {
            RequestMessage = request
        };

        return new Refit.ApiResponse<object>(request, httpResponse, content: null!, new Refit.RefitSettings());
    }
}
