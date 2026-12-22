using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit3;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using SFA.DAS.Apim.Shared.Exceptions;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicantApplications;
using SFA.DAS.MsaBrokerage.InnerApi.Requests;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;
using SFA.DAS.MsaBrokerage.Models;
using SFA.DAS.MsaBrokerage.Services;
using SFA.DAS.MsaBrokerage.UnitTests.TestHelpers;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.MsaBrokerage.UnitTests.Application.Queries;

public class WhenHandlingGetApplicantApplicationsQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Applications_Are_Returned_With_Vacancy_Details(
        GetApplicantApplicationsQuery query,
        GetApplicationsResponse applicationsResponse,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        [Frozen] Mock<IVacancyDetailsService> vacancyDetailsService,
        GetApplicantApplicationsQueryHandler handler)
    {
        // Arrange
        SetUpCandidate(candidateApiClient, query.ApplicantId, CandidateResponseBuilder.Completed);
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetApplicationsResponse>(
                It.Is<GetCandidateApplicationsRequest>(r => r.CandidateId == query.ApplicantId)))
            .ReturnsAsync(new ApiResponse<GetApplicationsResponse>(applicationsResponse, HttpStatusCode.OK, string.Empty));

        // Act
        var actual = await handler.Handle(query, CancellationToken.None);

        // Assert
        actual.ApplicantId.Should().Be(query.ApplicantId);
        actual.Applications.Select(a => a.Id).Should().BeEquivalentTo(applicationsResponse.Applications.Select(a => a.Id));
        vacancyDetailsService.Verify(x => x.AddVacancyDetails(It.IsAny<IEnumerable<CandidateApplication>>()), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_An_Empty_List_Is_Returned_When_There_Are_No_Applications(
        GetApplicantApplicationsQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantApplicationsQueryHandler handler)
    {
        // Arrange
        SetUpCandidate(candidateApiClient, query.ApplicantId, CandidateResponseBuilder.Completed);
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetApplicationsResponse>(It.IsAny<IGetApiRequest>()))
            .ReturnsAsync(new ApiResponse<GetApplicationsResponse>(null, HttpStatusCode.OK, string.Empty));

        // Act
        var actual = await handler.Handle(query, CancellationToken.None);

        // Assert
        actual.Should().NotBeNull();
        actual.Applications.Should().BeEmpty();
    }

    [Test, MoqAutoData]
    public async Task Then_Draft_Applications_Are_Left_Out(
        GetApplicantApplicationsQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantApplicationsQueryHandler handler)
    {
        // Arrange
        SetUpCandidate(candidateApiClient, query.ApplicantId, CandidateResponseBuilder.Completed);
        var unsuccessful = new ApplicationItem { Id = Guid.NewGuid(), VacancyReference = "VAC1000000001", Status = "UnSuccessful" };
        var draft = new ApplicationItem { Id = Guid.NewGuid(), VacancyReference = "VAC1000000002", Status = "Draft" };
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetApplicationsResponse>(It.IsAny<IGetApiRequest>()))
            .ReturnsAsync(new ApiResponse<GetApplicationsResponse>(
                new GetApplicationsResponse { Applications = [unsuccessful, draft] }, HttpStatusCode.OK, string.Empty));

        // Act
        var actual = await handler.Handle(query, CancellationToken.None);

        // Assert
        actual.Applications.Select(a => a.Id).Should().Equal(unsuccessful.Id);
    }

    [Test, MoqAutoData]
    public async Task Then_Null_Is_Returned_When_The_Candidate_Is_Not_Found(
        GetApplicantApplicationsQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantApplicationsQueryHandler handler)
    {
        // Arrange
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetCandidateResponse>(It.IsAny<IGetApiRequest>()))
            .ReturnsAsync(new ApiResponse<GetCandidateResponse>(null, HttpStatusCode.NotFound, string.Empty));

        // Act
        var actual = await handler.Handle(query, CancellationToken.None);

        // Assert
        actual.Should().BeNull();
    }

    [Test, MoqAutoData]
    public async Task Then_Null_Is_Returned_When_The_Candidate_Is_Deleted(
        GetApplicantApplicationsQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantApplicationsQueryHandler handler)
    {
        // Arrange
        SetUpCandidate(candidateApiClient, query.ApplicantId, CandidateResponseBuilder.Deleted);

        // Act
        var actual = await handler.Handle(query, CancellationToken.None);

        // Assert
        actual.Should().BeNull();
        candidateApiClient.Verify(x => x.GetWithResponseCode<GetApplicationsResponse>(It.IsAny<IGetApiRequest>()), Times.Never);
    }

    [Test, MoqAutoData]
    public async Task Then_An_Exception_Is_Thrown_If_The_Applications_Call_Fails(
        GetApplicantApplicationsQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantApplicationsQueryHandler handler)
    {
        // Arrange
        SetUpCandidate(candidateApiClient, query.ApplicantId, CandidateResponseBuilder.Completed);
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetApplicationsResponse>(It.IsAny<IGetApiRequest>()))
            .ReturnsAsync(new ApiResponse<GetApplicationsResponse>(null, HttpStatusCode.InternalServerError, "error"));

        // Act
        Func<Task> act = async () => await handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ApiResponseException>();
    }

    private static void SetUpCandidate(
        Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient, Guid id, int candidateStatus)
    {
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetCandidateResponse>(It.Is<GetCandidateRequest>(r => r.CandidateId == id)))
            .ReturnsAsync(new ApiResponse<GetCandidateResponse>(
                CandidateResponseBuilder.Build(id, candidateStatus), HttpStatusCode.OK, string.Empty));
    }
}
