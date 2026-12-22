using System.Net;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using Moq;
using SFA.DAS.AdminRoatp.Application.Commands.CreateProvider;
using SFA.DAS.AdminRoatp.Application.Commands.PostOrganisation;
using SFA.DAS.AdminRoatp.Infrastructure;
using SFA.DAS.AdminRoatp.InnerApi.Models;
using SFA.DAS.AdminRoatp.InnerApi.Requests;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.InnerApi;
using SFA.DAS.SharedOuterApi.Types.InnerApi.Requests.Roatp;
using SFA.DAS.SharedOuterApi.Types.InnerApi.Responses.Roatp.Common;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.AdminRoatp.UnitTests.Application.Commands.PostOrganisation;

public class PostOrganisationCommandHandlerTests
{
    [Test, MoqAutoData]
    public async Task Handle_CallsPostOrganisation(
        [Frozen] Mock<IRoatpServiceRestApiClient> roatpServiceRestApiClientMock,
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> roatpV2ApiClientMock,
        [Greedy] PostOrganisatonCommandHandler sut,
        PostOrganisationCommand command,
        CancellationToken cancellationToken
        )
    {
        command.ProviderType = ProviderType.Employer;
        HttpResponseMessage response = new HttpResponseMessage { StatusCode = HttpStatusCode.Created };

        roatpServiceRestApiClientMock
            .Setup(x => x.PostOrganisation(It.IsAny<PostOrganisationRequest>(), cancellationToken)).ReturnsAsync(response);

        var apiResponse = new ApiResponse<int>(1, HttpStatusCode.Created, string.Empty);
        roatpV2ApiClientMock.Setup(c => c.PostWithResponseCode<int>(It.IsAny<PostProviderRequest>(), true)).ReturnsAsync(apiResponse);
        roatpV2ApiClientMock.Setup(x => x.PostWithResponseCode<int>(It.IsAny<AddCourseTypesRequest>(), true)).ReturnsAsync(apiResponse);

        var actualResponse = await sut.Handle(command, cancellationToken);

        actualResponse.Should().Be(response.StatusCode);
        roatpServiceRestApiClientMock.Verify(api => api.PostOrganisation(It.Is<PostOrganisationRequest>(
            c => c.Ukprn == command.Ukprn
            && c.LegalName == command.LegalName
            && c.TradingName == command.TradingName
            && c.CompanyNumber == command.CompanyNumber
            && c.CharityNumber == command.CharityNumber
            && c.ProviderType == command.ProviderType
            && c.OrganisationTypeId == command.OrganisationTypeId
            && c.RequestingUserId == command.RequestingUserDisplayName
            ), cancellationToken), Times.Once);
    }

    [Test, RecursiveMoqInlineAutoData]
    public async Task Handle_CallsPostOrganisation_Unsuccessful(
        [Frozen] Mock<IRoatpServiceRestApiClient> roatpServiceRestApiClientMock,
        [Greedy] PostOrganisatonCommandHandler sut,
        PostOrganisationCommand command,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage response = new HttpResponseMessage { StatusCode = HttpStatusCode.BadRequest };

        roatpServiceRestApiClientMock
            .Setup(x => x.PostOrganisation(It.IsAny<PostOrganisationRequest>(), cancellationToken)).ReturnsAsync(response);

        var actualResponse = await sut.Handle(command, cancellationToken);

        actualResponse.Should().Be(HttpStatusCode.BadRequest);
        roatpServiceRestApiClientMock.Verify(api => api.PostOrganisation(It.Is<PostOrganisationRequest>(
            c => c.Ukprn == command.Ukprn
                 && c.LegalName == command.LegalName
                 && c.TradingName == command.TradingName
                 && c.CompanyNumber == command.CompanyNumber
                 && c.CharityNumber == command.CharityNumber
                 && c.ProviderType == command.ProviderType
                 && c.OrganisationTypeId == command.OrganisationTypeId
                 && c.RequestingUserId == command.RequestingUserDisplayName
        ), cancellationToken), Times.Once);
    }

    [Test]
    [RecursiveMoqInlineAutoData(HttpStatusCode.Created, true, true, 1)]
    [RecursiveMoqInlineAutoData(HttpStatusCode.Created, true, false, 1)]
    [RecursiveMoqInlineAutoData(HttpStatusCode.Created, false, true, 1)]
    [RecursiveMoqInlineAutoData(HttpStatusCode.Created, false, false, 1)]
    [RecursiveMoqInlineAutoData(HttpStatusCode.BadRequest, true, true, 0)]
    public async Task Handle_CallsPutCourseTypes(
        HttpStatusCode postOrganisationStatus,
        bool deliversApprenticeships,
        bool deliversApprenticeshipUnits,
        int callsPutCourseTypesCount,
        [Frozen] Mock<IRoatpServiceRestApiClient> roatpServiceRestApiClientMock,
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> roatpV2ApiClientMock,
        [Greedy] PostOrganisatonCommandHandler sut,
        PostOrganisationCommand command,
        int ukprn,
        CancellationToken cancellationToken
    )
    {
        command.Ukprn = ukprn;
        command.DeliversApprenticeships = deliversApprenticeships;
        command.DeliversApprenticeshipUnits = deliversApprenticeshipUnits;
        command.ProviderType = ProviderType.Employer;

        var courseTypes = new List<int>();

        if (deliversApprenticeships) courseTypes.Add((int)CourseType.Apprenticeship);
        if (deliversApprenticeshipUnits) courseTypes.Add((int)CourseType.ShortCourse);


        HttpResponseMessage response = new HttpResponseMessage { StatusCode = postOrganisationStatus };

        roatpServiceRestApiClientMock
            .Setup(x => x.PostOrganisation(It.IsAny<PostOrganisationRequest>(), cancellationToken)).ReturnsAsync(response);

        var apiResponse = new ApiResponse<int>(1, HttpStatusCode.Created, string.Empty);
        roatpV2ApiClientMock.Setup(c => c.PostWithResponseCode<int>(It.IsAny<PostProviderRequest>(), true)).ReturnsAsync(apiResponse);
        roatpV2ApiClientMock.Setup(x => x.PostWithResponseCode<int>(It.IsAny<AddCourseTypesRequest>(), true)).ReturnsAsync(apiResponse);

        var actualResponse = await sut.Handle(command, cancellationToken);

        actualResponse.Should().Be(response.StatusCode);
        roatpServiceRestApiClientMock.Verify(api => api.PostOrganisation(It.Is<PostOrganisationRequest>(
            c => c.Ukprn == command.Ukprn
                 && c.Ukprn == ukprn
                 && c.LegalName == command.LegalName
                 && c.TradingName == command.TradingName
                 && c.CompanyNumber == command.CompanyNumber
                 && c.CharityNumber == command.CharityNumber
                 && c.ProviderType == command.ProviderType
                 && c.OrganisationTypeId == command.OrganisationTypeId
                 && c.RequestingUserId == command.RequestingUserDisplayName
        ), cancellationToken), Times.Once);

        roatpServiceRestApiClientMock.Verify(api => api.PutCourseTypes(ukprn, It.Is<UpdateCourseTypesModel>(
            c => c.UserId == command.RequestingUserDisplayName
            && c.CourseTypeIds.Count() == courseTypes.Count
            ), cancellationToken), Times.Exactly(callsPutCourseTypesCount));
    }


    [Test]
    [RecursiveMoqInlineAutoData(HttpStatusCode.Created, ProviderType.Main, 1)]
    [RecursiveMoqInlineAutoData(HttpStatusCode.BadRequest, ProviderType.Main, 0)]
    [RecursiveMoqInlineAutoData(HttpStatusCode.Created, ProviderType.Employer, 0)]
    [RecursiveMoqInlineAutoData(HttpStatusCode.Created, ProviderType.Supporting, 0)]
    public async Task WhenPostingOrganisation_ThenCreatesProvider(
        HttpStatusCode postOrganisationStatus,
        ProviderType providerType,
        int callsPostProvidersCount,
        [Frozen] Mock<IRoatpServiceRestApiClient> roatpServiceRestApiClientMock,
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> roatpV2ApiClientMock,
        [Greedy] PostOrganisatonCommandHandler sut,
        PostOrganisationCommand command,
        int ukprn,
        CancellationToken cancellationToken
    )
    {
        command.Ukprn = ukprn;
        command.ProviderType = providerType;

        HttpResponseMessage response = new HttpResponseMessage { StatusCode = postOrganisationStatus };

        roatpServiceRestApiClientMock
            .Setup(x => x.PostOrganisation(It.IsAny<PostOrganisationRequest>(), cancellationToken)).ReturnsAsync(response);

        var apiResponse = new ApiResponse<int>(1, HttpStatusCode.Created, string.Empty);

        roatpV2ApiClientMock.Setup(c => c.PostWithResponseCode<int>(It.IsAny<PostProviderRequest>(
        ), true)).ReturnsAsync(apiResponse);

        roatpV2ApiClientMock.Setup(x => x.PostWithResponseCode<int>(It.IsAny<AddCourseTypesRequest>(), true)).ReturnsAsync(apiResponse);

        var actualResponse = await sut.Handle(command, cancellationToken);

        using (new AssertionScope())
        {
            actualResponse.Should().Be(response.StatusCode);
            roatpServiceRestApiClientMock.Verify(api => api.PostOrganisation(It.Is<PostOrganisationRequest>(
                c => c.Ukprn == command.Ukprn
                     && c.Ukprn == ukprn
                     && c.LegalName == command.LegalName
                     && c.TradingName == command.TradingName
                     && c.CompanyNumber == command.CompanyNumber
                     && c.CharityNumber == command.CharityNumber
                     && c.ProviderType == command.ProviderType
                     && c.OrganisationTypeId == command.OrganisationTypeId
                     && c.RequestingUserId == command.RequestingUserDisplayName
            ), cancellationToken), Times.Once);

            roatpV2ApiClientMock.Verify(c => c.PostWithResponseCode<int>(It.Is<PostProviderRequest>(
                c => c.PostUrl == "providers"
                && ((CreateProviderModel)c.Data).UserId == command.RequestingUserId
                && ((CreateProviderModel)c.Data).UserDisplayName == command.RequestingUserDisplayName
                && ((CreateProviderModel)c.Data).Ukprn == command.Ukprn
                && ((CreateProviderModel)c.Data).LegalName == command.LegalName
                && ((CreateProviderModel)c.Data).TradingName == command.TradingName
            ), true), Times.Exactly(callsPostProvidersCount));
        }
    }

    [Test]
    [RecursiveMoqInlineAutoData(ProviderType.Main, true, true)]
    [RecursiveMoqInlineAutoData(ProviderType.Main, true, false)]
    [RecursiveMoqInlineAutoData(ProviderType.Main, false, true)]
    [RecursiveMoqInlineAutoData(ProviderType.Main, false, false)]
    [RecursiveMoqInlineAutoData(ProviderType.Employer, true, true)]
    [RecursiveMoqInlineAutoData(ProviderType.Employer, true, false)]
    [RecursiveMoqInlineAutoData(ProviderType.Employer, false, true)]
    [RecursiveMoqInlineAutoData(ProviderType.Employer, false, false)]
    public async Task Handle_OnSuccessfullyCreatingMainOrEmployerProvider_UpdatesCourseTypeInCM(
        ProviderType providerType,
        bool deliversApprenticeships,
        bool deliversApprenticeshipUnits,
        [Frozen] Mock<IRoatpServiceRestApiClient> roatpServiceRestApiClientMock,
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> roatpV2ApiClientMock,
        [Greedy] PostOrganisatonCommandHandler sut,
        PostOrganisationCommand command,
        int ukprn,
        CancellationToken cancellationToken)
    {
        command.Ukprn = ukprn;
        command.ProviderType = providerType;
        command.DeliversApprenticeships = deliversApprenticeships;
        command.DeliversApprenticeshipUnits = deliversApprenticeshipUnits;

        var courseTypes = new List<int>();

        if (deliversApprenticeships) courseTypes.Add((int)CourseType.Apprenticeship);

        if (deliversApprenticeshipUnits) courseTypes.Add((int)CourseType.ShortCourse);

        var expectedCourseTypeNames = courseTypes.Select(x => (CourseType)x).ToArray();

        var response = new HttpResponseMessage { StatusCode = HttpStatusCode.Created };

        roatpServiceRestApiClientMock
            .Setup(x => x.PostOrganisation(It.IsAny<PostOrganisationRequest>(), cancellationToken))
            .ReturnsAsync(response);

        var apiResponse = new ApiResponse<int>(1, HttpStatusCode.Created, string.Empty);

        roatpV2ApiClientMock
            .Setup(x => x.PostWithResponseCode<int>(It.IsAny<PostProviderRequest>(), true))
            .ReturnsAsync(apiResponse);

        roatpV2ApiClientMock
            .Setup(x => x.PostWithResponseCode<int>(It.IsAny<AddCourseTypesRequest>(), true))
            .ReturnsAsync(apiResponse);

        var actualResponse = await sut.Handle(command, cancellationToken);

        actualResponse.Should().Be(HttpStatusCode.Created);

        roatpV2ApiClientMock.Verify(
            x => x.PostWithResponseCode<int>(
                It.Is<AddCourseTypesRequest>(request =>
                    request.Ukprn == ukprn
                    && request.PostUrl == $"/providers/{ukprn}/course-types"
                    && request.Data is AddCourseTypesModel
                    && ((AddCourseTypesModel)request.Data).UserId == command.RequestingUserId
                    && ((AddCourseTypesModel)request.Data).UserDisplayName == command.RequestingUserDisplayName
                    && ((AddCourseTypesModel)request.Data).CourseTypes.SequenceEqual(expectedCourseTypeNames)), true)
            , Times.Once);
    }

    [Test]
    [RecursiveMoqInlineAutoData]
    public async Task Handle_SupportingProvider_DoesNotUpdateCourseTypeInCM(
        [Frozen] Mock<IRoatpServiceRestApiClient> roatpServiceRestApiClientMock,
        [Frozen] Mock<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>> roatpV2ApiClientMock,
        [Greedy] PostOrganisatonCommandHandler sut,
        PostOrganisationCommand command,
        int ukprn,
        CancellationToken cancellationToken)
    {
        command.ProviderType = ProviderType.Supporting;

        var response = new HttpResponseMessage { StatusCode = HttpStatusCode.Created };

        roatpServiceRestApiClientMock
            .Setup(x => x.PostOrganisation(It.IsAny<PostOrganisationRequest>(), cancellationToken))
            .ReturnsAsync(response);

        var apiResponse = new ApiResponse<int>(1, HttpStatusCode.Created, string.Empty);

        roatpV2ApiClientMock
            .Setup(x => x.PostWithResponseCode<int>(It.IsAny<PostProviderRequest>(), true))
            .ReturnsAsync(apiResponse);

        roatpV2ApiClientMock
            .Setup(x => x.PostWithResponseCode<int>(It.IsAny<AddCourseTypesRequest>(), true))
            .ReturnsAsync(apiResponse);

        var actualResponse = await sut.Handle(command, cancellationToken);

        actualResponse.Should().Be(HttpStatusCode.Created);

        roatpV2ApiClientMock.Verify(
            x => x.PostWithResponseCode<int>(It.IsAny<AddCourseTypesRequest>()),
            Times.Never);
    }
}
