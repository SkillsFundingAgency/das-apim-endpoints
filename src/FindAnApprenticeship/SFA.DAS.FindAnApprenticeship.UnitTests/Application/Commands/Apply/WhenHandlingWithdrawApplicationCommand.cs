using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.FindAnApprenticeship.Application.Commands.Apply.WithdrawApplication;
using SFA.DAS.FindAnApprenticeship.Domain.Models;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Responses;
using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Responses;
using SFA.DAS.FindAnApprenticeship.InnerApi.RecruitApi.Responses;
using SFA.DAS.FindAnApprenticeship.Interfaces;
using SFA.DAS.Notifications.Messages.Commands;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using System.Net;
using Address = SFA.DAS.SharedOuterApi.Types.Models.Address;
using AvailableWhere = SFA.DAS.Recruit.Contracts.ApiResponses.AvailableWhere;
using IRecruitApiClient = SFA.DAS.Recruit.Contracts.Client.IRecruitApiClient<SFA.DAS.Recruit.Contracts.Client.RecruitApiConfiguration>;

namespace SFA.DAS.FindAnApprenticeship.UnitTests.Application.Commands.Apply;

public class WhenHandlingWithdrawApplicationCommand
{
    [Test]
    [MoqInlineAutoData("address1", "address2", "address3", "address4", "postcode", "address4 (postcode)", AvailableWhere.OneLocation)]
    [MoqInlineAutoData("address1", "address2", "address3", null, "postcode", "address3 (postcode)", AvailableWhere.OneLocation)]
    [MoqInlineAutoData("address1", "address2", null, null, "postcode", "address2 (postcode)", AvailableWhere.OneLocation)]
    [MoqInlineAutoData("address1", null, null, null, "postcode", "address1 (postcode)", AvailableWhere.OneLocation)]
    [MoqInlineAutoData("address1", "address2", "address3", "address4", "postcode", "Recruiting nationally", AvailableWhere.AcrossEngland)]
    [MoqInlineAutoData("address1", "address2", "address3", null, "postcode", "Recruiting nationally", AvailableWhere.AcrossEngland)]
    [MoqInlineAutoData("address1", "address2", null, null, "postcode", "Recruiting nationally", AvailableWhere.AcrossEngland)]
    [MoqInlineAutoData("address1", null, null, null, "postcode", "Recruiting nationally", AvailableWhere.AcrossEngland)]
    public async Task Then_The_Application_Is_Withdrawn_From_Recruit_Status_Updated_And_Email_Sent(
        string address1,
        string address2,
        string address3,
        string address4,
        string postcode,
        string expectedAddress,
        AvailableWhere employerLocationOption,
        long vacancyRef,
        WithdrawApplicationCommand request,
        GetApplicationApiResponse applicationApiResponse,
        EmailEnvironmentHelper emailEnvironmentHelper,
        GetApprenticeshipVacancyItemResponse vacancyResponse,
        GetApplicationReviewResponse applicationReview,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        [Frozen] Mock<INotificationService> notificationService,
        [Frozen] Mock<IVacancyService> vacancyService,
        WithdrawApplicationCommandHandler handler)
    {
        vacancyResponse.Address.AddressLine1 = address1;
        vacancyResponse.Address.AddressLine2 = address2;
        vacancyResponse.Address.AddressLine3 = address3;
        vacancyResponse.Address.AddressLine4 = address4;
        vacancyResponse.Address.Postcode = postcode;
        vacancyResponse.EmployerLocationOption = employerLocationOption;
        var expectedDate = DateTime.UtcNow;

        applicationApiResponse.VacancyReference = $"VAC{vacancyRef}";
        applicationApiResponse.Status = ApplicationStatus.Submitted;

        var expectedGetApplicationRequest =
            new GetApplicationApiRequest(request.CandidateId, request.ApplicationId, true);
        candidateApiClient
            .Setup(x => x.Get<GetApplicationApiResponse>(
                It.Is<GetApplicationApiRequest>(c =>
                    c.GetUrl == expectedGetApplicationRequest.GetUrl
                )))
            .ReturnsAsync(applicationApiResponse);
        candidateApiClient.Setup(x => x.PatchWithResponseCode(It.IsAny<PatchApplicationApiRequest>())).ReturnsAsync(new ApiResponse<string>("", HttpStatusCode.Accepted, ""));

        recruitApiClient.Setup(x => x.PatchWithResponseCode(It.IsAny<PatchApplicationreviewsByApplicationIdApiRequest>()))
            .ReturnsAsync(new ApiResponse<string>("", HttpStatusCode.OK, null));
        recruitApiClient.Setup(x => x.GetWithResponseCode<GetApplicationReviewResponse>(It.Is<GetApplicationreviewsApiRequest>(c => c.GetUrl.Contains(request.ApplicationId.ToString()))))
            .ReturnsAsync(new ApiResponse<GetApplicationReviewResponse>(applicationReview, HttpStatusCode.OK, null));
        vacancyService.Setup(x => x.GetVacancy(applicationApiResponse.VacancyReference)).ReturnsAsync(vacancyResponse);
        vacancyService.Setup(x => x.GetVacancyWorkLocation(vacancyResponse, true)).Returns(expectedAddress);

        var actual = await handler.Handle(request, CancellationToken.None);

        actual.Should().BeTrue();
        candidateApiClient.Verify(x => x.PatchWithResponseCode(It.Is<PatchApplicationApiRequest>(c =>
            c.PatchUrl.Contains(request.ApplicationId.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
            c.PatchUrl.Contains(request.CandidateId.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
            c.Data.Operations[0].path == "/Status" &&
            (ApplicationStatus)c.Data.Operations[0].value == ApplicationStatus.Withdrawn
        )), Times.Once);
        notificationService.Verify(x => x.Send(
            It.Is<SendEmailCommand>(c =>
                c.RecipientsAddress == applicationApiResponse.Candidate.Email
                && c.TemplateId == emailEnvironmentHelper.WithdrawApplicationEmailTemplateId
                && c.Tokens["firstName"] == applicationApiResponse.Candidate.FirstName
                && c.Tokens["vacancy"] == vacancyResponse.Title
                && c.Tokens["employer"] == vacancyResponse.EmployerName
                && c.Tokens["location"] == $"{expectedAddress}"
            )
        ), Times.Once);

        recruitApiClient.Verify(x => x.PatchWithResponseCode(It.Is<PatchApplicationreviewsByApplicationIdApiRequest>(c =>
            c.PatchUrl.Contains(applicationReview.Id.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
            c.Data.Operations[0].path == "/withdrawnDate" &&
            ((DateTime)c.Data.Operations[0].value).Date == expectedDate.Date
        )), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_If_Already_Withdrawn_Not_Submitted(
        long vacancyRef,
        WithdrawApplicationCommand request,
        GetApplicationApiResponse applicationApiResponse,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        [Frozen] Mock<INotificationService> notificationService,
        WithdrawApplicationCommandHandler handler)
    {
        applicationApiResponse.VacancyReference = $"VAC{vacancyRef}";
        applicationApiResponse.Status = ApplicationStatus.Withdrawn;
        var expectedGetApplicationRequest =
            new GetApplicationApiRequest(request.CandidateId, request.ApplicationId, true);
        candidateApiClient
            .Setup(x => x.Get<GetApplicationApiResponse>(
                It.Is<GetApplicationApiRequest>(c =>
                    c.GetUrl == expectedGetApplicationRequest.GetUrl
                )))
            .ReturnsAsync(applicationApiResponse);

        var actual = await handler.Handle(request, CancellationToken.None);

        actual.Should().BeFalse();
        candidateApiClient.Verify(x => x.PatchWithResponseCode(It.IsAny<PatchApplicationApiRequest>()), Times.Never());
        recruitApiClient.Verify(x => x.PatchWithResponseCode(It.Is<PatchApplicationreviewsByApplicationIdApiRequest>(c =>
            c.PatchUrl.Contains(request.ApplicationId.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
            c.Data.Operations[0].path == "/WithdrawnDate" &&
            DateTime.Parse(c.Data.Operations[0].value.ToString()!).Date == DateTime.UtcNow.Date
        )), Times.Never);
        notificationService.Verify(x => x.Send(
            It.IsAny<SendEmailCommand>()), Times.Never());
    }

    [Test, MoqAutoData]
    public async Task Then_If_Not_Found_Then_Not_Submitted(
        WithdrawApplicationCommand request,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        [Frozen] Mock<INotificationService> notificationService,
        WithdrawApplicationCommandHandler handler)
    {
        var expectedGetApplicationRequest =
            new GetApplicationApiRequest(request.CandidateId, request.ApplicationId, true);
        candidateApiClient
            .Setup(x => x.Get<GetApplicationApiResponse>(
                It.Is<GetApplicationApiRequest>(c =>
                    c.GetUrl == expectedGetApplicationRequest.GetUrl
                )))!
            .ReturnsAsync((GetApplicationApiResponse)null!);

        var actual = await handler.Handle(request, CancellationToken.None);

        actual.Should().BeFalse();
        candidateApiClient.Verify(x => x.PatchWithResponseCode(It.IsAny<PatchApplicationApiRequest>()), Times.Never());
        recruitApiClient.Verify(x => x.PatchWithResponseCode(It.Is<PatchApplicationreviewsByApplicationIdApiRequest>(c =>
            c.PatchUrl.Contains(request.ApplicationId.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
            c.Data.Operations[0].path == "/WithdrawnDate" &&
            DateTime.Parse(c.Data.Operations[0].value.ToString()!).Date == DateTime.UtcNow.Date
        )), Times.Never);
        notificationService.Verify(x => x.Send(
            It.IsAny<SendEmailCommand>()), Times.Never());
    }

    [Test]
    [MoqInlineAutoData("address1", "address2", "address3", "address4", "postcode", "address4 (postcode)", AvailableWhere.OneLocation)]
    [MoqInlineAutoData("address1", "address2", "address3", null, "postcode", "address3 (postcode)", AvailableWhere.OneLocation)]
    [MoqInlineAutoData("address1", "address2", null, null, "postcode", "address2 (postcode)", AvailableWhere.OneLocation)]
    [MoqInlineAutoData("address1", null, null, null, "postcode", "address1 (postcode)", AvailableWhere.OneLocation)]
    [MoqInlineAutoData("address1", "address2", "address3", "address4", "postcode", "Recruiting nationally", AvailableWhere.AcrossEngland)]
    [MoqInlineAutoData("address1", "address2", "address3", null, "postcode", "Recruiting nationally", AvailableWhere.AcrossEngland)]
    [MoqInlineAutoData("address1", "address2", null, null, "postcode", "Recruiting nationally", AvailableWhere.AcrossEngland)]
    [MoqInlineAutoData("address1", null, null, null, "postcode", "Recruiting nationally", AvailableWhere.AcrossEngland)]
    public async Task Then_The_Vacancy_Is_Closed_Application_Status_Updated_And_Email_Sent(
        string address1,
        string address2,
        string address3,
        string address4,
        string postcode,
        string expectedAddress,
        AvailableWhere employerLocationOption,
        long vacancyRef,
        WithdrawApplicationCommand request,
        GetApplicationApiResponse applicationApiResponse,
        EmailEnvironmentHelper emailEnvironmentHelper,
        GetClosedVacancyResponse closedVacancyResponse,
        GetApplicationReviewResponse applicationReview,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        [Frozen] Mock<INotificationService> notificationService,
        [Frozen] Mock<IVacancyService> vacancyService,
        WithdrawApplicationCommandHandler handler)
    {
        closedVacancyResponse.Address.AddressLine1 = address1;
        closedVacancyResponse.Address.AddressLine2 = address2;
        closedVacancyResponse.Address.AddressLine3 = address3;
        closedVacancyResponse.Address.AddressLine4 = address4;
        closedVacancyResponse.Address.Postcode = postcode;
        closedVacancyResponse.EmployerLocationOption = employerLocationOption;
        applicationApiResponse.VacancyReference = $"VAC{vacancyRef}";
        applicationApiResponse.Status = ApplicationStatus.Submitted;
        var expectedGetApplicationRequest =
            new GetApplicationApiRequest(request.CandidateId, request.ApplicationId, true);
        candidateApiClient
            .Setup(x => x.Get<GetApplicationApiResponse>(
                It.Is<GetApplicationApiRequest>(c =>
                    c.GetUrl == expectedGetApplicationRequest.GetUrl
                )))
            .ReturnsAsync(applicationApiResponse);
        candidateApiClient.Setup(x => x.PatchWithResponseCode(It.IsAny<PatchApplicationApiRequest>())).ReturnsAsync(new ApiResponse<string>("", HttpStatusCode.Accepted, ""));
        recruitApiClient.Setup(x => x.PatchWithResponseCode(It.IsAny<PatchApplicationreviewsByApplicationIdApiRequest>()))
            .ReturnsAsync(new ApiResponse<string>("", HttpStatusCode.OK, null));
        recruitApiClient.Setup(x => x.GetWithResponseCode<GetApplicationReviewResponse>(It.Is<GetApplicationreviewsApiRequest>(c => c.GetUrl.Contains(request.ApplicationId.ToString()))))
            .ReturnsAsync(new ApiResponse<GetApplicationReviewResponse>(applicationReview, HttpStatusCode.OK, null));
        vacancyService.Setup(x => x.GetVacancy(applicationApiResponse.VacancyReference)).ReturnsAsync((GetApprenticeshipVacancyItemResponse)null!);
        vacancyService.Setup(x => x.GetClosedVacancy(applicationApiResponse.VacancyReference)).ReturnsAsync(closedVacancyResponse);
        vacancyService.Setup(x => x.GetVacancyWorkLocation(closedVacancyResponse, true)).Returns(expectedAddress);

        var actual = await handler.Handle(request, CancellationToken.None);

        actual.Should().BeTrue();
        candidateApiClient.Verify(x => x.PatchWithResponseCode(It.Is<PatchApplicationApiRequest>(c =>
            c.PatchUrl.Contains(request.ApplicationId.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
            c.PatchUrl.Contains(request.CandidateId.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
            c.Data.Operations[0].path == "/Status" &&
            (ApplicationStatus)c.Data.Operations[0].value == ApplicationStatus.Withdrawn
        )), Times.Once);
        notificationService.Verify(x => x.Send(
            It.Is<SendEmailCommand>(c =>
                c.RecipientsAddress == applicationApiResponse.Candidate.Email
                && c.TemplateId == emailEnvironmentHelper.WithdrawApplicationEmailTemplateId
                && c.Tokens["firstName"] == applicationApiResponse.Candidate.FirstName
                && c.Tokens["vacancy"] == closedVacancyResponse.Title
                && c.Tokens["employer"] == closedVacancyResponse.EmployerName
                && c.Tokens["location"] == $"{expectedAddress}"
            )
        ), Times.Once);
        recruitApiClient.Verify(x => x.PatchWithResponseCode(It.Is<PatchApplicationreviewsByApplicationIdApiRequest>(c =>
                    c.PatchUrl.Contains(applicationReview.Id.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
                    c.Data.Operations[0].path == "/withdrawnDate" &&
                    DateTime.Parse(c.Data.Operations[0].value.ToString()!).Date == DateTime.UtcNow.Date
                )), Times.Once);
    }

    [Test]
    [MoqAutoData]
    public async Task Then_The_Vacancy_With_MultipleLocations_Is_Closed_Application_Status_Updated_And_Email_Sent(
        List<Address> addresses,
        long vacancyRef,
        WithdrawApplicationCommand request,
        GetApplicationApiResponse applicationApiResponse,
        EmailEnvironmentHelper emailEnvironmentHelper,
        GetClosedVacancyResponse closedVacancyResponse,
        GetApplicationReviewResponse applicationReview,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        [Frozen] Mock<INotificationService> notificationService,
        [Frozen] Mock<IVacancyService> vacancyService,
        WithdrawApplicationCommandHandler handler)
    {
        const string expectedAddress = "City1, City2, City3";
        closedVacancyResponse.EmployerLocations = addresses;
        closedVacancyResponse.EmployerLocationOption = AvailableWhere.MultipleLocations;
        applicationApiResponse.VacancyReference = $"VAC{vacancyRef}";
        applicationApiResponse.Status = ApplicationStatus.Submitted;
        var expectedGetApplicationRequest =
            new GetApplicationApiRequest(request.CandidateId, request.ApplicationId, true);
        candidateApiClient
            .Setup(x => x.Get<GetApplicationApiResponse>(
                It.Is<GetApplicationApiRequest>(c =>
                    c.GetUrl == expectedGetApplicationRequest.GetUrl
                )))
            .ReturnsAsync(applicationApiResponse);
        candidateApiClient.Setup(x => x.PatchWithResponseCode(It.IsAny<PatchApplicationApiRequest>())).ReturnsAsync(new ApiResponse<string>("", HttpStatusCode.Accepted, ""));
        recruitApiClient.Setup(x => x.PatchWithResponseCode(It.IsAny<PatchApplicationreviewsByApplicationIdApiRequest>()))
            .ReturnsAsync(new ApiResponse<string>("", HttpStatusCode.OK, null));
        recruitApiClient.Setup(x => x.GetWithResponseCode<GetApplicationReviewResponse>(It.Is<GetApplicationreviewsApiRequest>(c => c.GetUrl.Contains(request.ApplicationId.ToString()))))
            .ReturnsAsync(new ApiResponse<GetApplicationReviewResponse>(applicationReview, HttpStatusCode.OK, null));
        vacancyService.Setup(x => x.GetVacancy(applicationApiResponse.VacancyReference)).ReturnsAsync((GetApprenticeshipVacancyItemResponse)null!);
        vacancyService.Setup(x => x.GetClosedVacancy(applicationApiResponse.VacancyReference)).ReturnsAsync(closedVacancyResponse);
        vacancyService.Setup(x => x.GetVacancyWorkLocation(closedVacancyResponse, true)).Returns(expectedAddress);

        var actual = await handler.Handle(request, CancellationToken.None);

        actual.Should().BeTrue();
        candidateApiClient.Verify(x => x.PatchWithResponseCode(It.Is<PatchApplicationApiRequest>(c =>
            c.PatchUrl.Contains(request.ApplicationId.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
            c.PatchUrl.Contains(request.CandidateId.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
            c.Data.Operations[0].path == "/Status" &&
            (ApplicationStatus)c.Data.Operations[0].value == ApplicationStatus.Withdrawn
        )), Times.Once);
        notificationService.Verify(x => x.Send(
            It.Is<SendEmailCommand>(c =>
                c.RecipientsAddress == applicationApiResponse.Candidate.Email
                && c.TemplateId == emailEnvironmentHelper.WithdrawApplicationEmailTemplateId
                && c.Tokens["firstName"] == applicationApiResponse.Candidate.FirstName
                && c.Tokens["vacancy"] == closedVacancyResponse.Title
                && c.Tokens["employer"] == closedVacancyResponse.EmployerName
                && c.Tokens["location"] == $"{expectedAddress}"
            )
        ), Times.Once);
    }

    [Test]
    [MoqAutoData]
    public async Task Then_The_Vacancy_With_Anon_ML_Is_Closed_Application_Status_Updated_And_Email_Sent(
        long vacancyRef,
        WithdrawApplicationCommand request,
        GetApplicationApiResponse applicationApiResponse,
        EmailEnvironmentHelper emailEnvironmentHelper,
        GetClosedVacancyResponse closedVacancyResponse,
        GetApplicationReviewResponse applicationReview,
        [Frozen] Mock<IRecruitApiClient> recruitApiClient,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        [Frozen] Mock<INotificationService> notificationService,
        [Frozen] Mock<IVacancyService> vacancyService,
        WithdrawApplicationCommandHandler handler)
    {
        const string expectedAddress = "Leeds and 2 other available locations";
        closedVacancyResponse.EmployerLocations =
        [
            new Address {AddressLine3 = "Leeds", Postcode = "LS6"},
            new Address {AddressLine3 = "Leeds", Postcode = "LS6"},
            new Address {AddressLine3 = "Leeds", Postcode = "LS16"},
            new Address {AddressLine3 = "Leeds", Postcode = "LS9"},
            new Address {AddressLine3 = "Leeds", Postcode = "LS9"}
        ];
        closedVacancyResponse.EmployerLocationOption = AvailableWhere.MultipleLocations;
        applicationApiResponse.VacancyReference = $"VAC{vacancyRef}";
        applicationApiResponse.Status = ApplicationStatus.Submitted;
        var expectedGetApplicationRequest =
            new GetApplicationApiRequest(request.CandidateId, request.ApplicationId, true);
        candidateApiClient
            .Setup(x => x.Get<GetApplicationApiResponse>(
                It.Is<GetApplicationApiRequest>(c =>
                    c.GetUrl == expectedGetApplicationRequest.GetUrl
                )))
            .ReturnsAsync(applicationApiResponse);
        candidateApiClient.Setup(x => x.PatchWithResponseCode(It.IsAny<PatchApplicationApiRequest>())).ReturnsAsync(new ApiResponse<string>("", HttpStatusCode.Accepted, ""));

        recruitApiClient.Setup(x => x.PatchWithResponseCode(It.IsAny<PatchApplicationreviewsByApplicationIdApiRequest>()))
            .ReturnsAsync(new ApiResponse<string>("", HttpStatusCode.OK, null));
        recruitApiClient.Setup(x => x.GetWithResponseCode<GetApplicationReviewResponse>(It.Is<GetApplicationreviewsApiRequest>(c => c.GetUrl.Contains(request.ApplicationId.ToString()))))
            .ReturnsAsync(new ApiResponse<GetApplicationReviewResponse>(applicationReview, HttpStatusCode.OK, null));
        vacancyService.Setup(x => x.GetVacancy(applicationApiResponse.VacancyReference)).ReturnsAsync((GetApprenticeshipVacancyItemResponse)null!);
        vacancyService.Setup(x => x.GetClosedVacancy(applicationApiResponse.VacancyReference)).ReturnsAsync(closedVacancyResponse);
        vacancyService.Setup(x => x.GetVacancyWorkLocation(closedVacancyResponse, true)).Returns(expectedAddress);

        var actual = await handler.Handle(request, CancellationToken.None);

        actual.Should().BeTrue();
        candidateApiClient.Verify(x => x.PatchWithResponseCode(It.Is<PatchApplicationApiRequest>(c =>
            c.PatchUrl.Contains(request.ApplicationId.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
            c.PatchUrl.Contains(request.CandidateId.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
            c.Data.Operations[0].path == "/Status" &&
            (ApplicationStatus)c.Data.Operations[0].value == ApplicationStatus.Withdrawn
        )), Times.Once);
        notificationService.Verify(x => x.Send(
            It.Is<SendEmailCommand>(c =>
                c.RecipientsAddress == applicationApiResponse.Candidate.Email
                && c.TemplateId == emailEnvironmentHelper.WithdrawApplicationEmailTemplateId
                && c.Tokens["firstName"] == applicationApiResponse.Candidate.FirstName
                && c.Tokens["vacancy"] == closedVacancyResponse.Title
                && c.Tokens["employer"] == closedVacancyResponse.EmployerName
                && c.Tokens["location"] == $"{expectedAddress}"
            )
        ), Times.Once);
        recruitApiClient.Verify(x => x.PatchWithResponseCode(It.Is<PatchApplicationreviewsByApplicationIdApiRequest>(c =>
            c.PatchUrl.Contains(applicationReview.Id.ToString(), StringComparison.CurrentCultureIgnoreCase) &&
            c.Data.Operations[0].path == "/withdrawnDate" &&
            DateTime.Parse(c.Data.Operations[0].value.ToString()!).Date == DateTime.UtcNow.Date
        )), Times.Once);
    }
}