using System;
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
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicant;
using SFA.DAS.MsaBrokerage.InnerApi.Requests;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;
using SFA.DAS.MsaBrokerage.UnitTests.TestHelpers;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.MsaBrokerage.UnitTests.Application.Queries;

public class WhenHandlingGetApplicantQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Applicant_Is_Returned(
        GetApplicantQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantQueryHandler handler)
    {
        // Arrange
        var candidate = CandidateResponseBuilder.Build(query.ApplicantId);
        SetUpCandidate(candidateApiClient, candidate);

        // Act
        var actual = await handler.Handle(query, CancellationToken.None);

        // Assert
        actual.Applicant.Id.Should().Be(query.ApplicantId);
        actual.Applicant.Email.Should().Be(candidate.Email);
        candidateApiClient.Verify(x => x.GetWithResponseCode<GetApplicationsResponse>(It.IsAny<IGetApiRequest>()), Times.Never);
    }

    [Test, MoqAutoData]
    public async Task Then_Null_Is_Returned_When_The_Candidate_Is_Not_Found(
        GetApplicantQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantQueryHandler handler)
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
        GetApplicantQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantQueryHandler handler)
    {
        // Arrange
        SetUpCandidate(candidateApiClient, CandidateResponseBuilder.Build(query.ApplicantId, CandidateResponseBuilder.Deleted));

        // Act
        var actual = await handler.Handle(query, CancellationToken.None);

        // Assert
        actual.Should().BeNull();
    }

    [Test, MoqAutoData]
    public async Task Then_An_Exception_Is_Thrown_If_The_Candidate_Call_Fails(
        GetApplicantQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantQueryHandler handler)
    {
        // Arrange
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetCandidateResponse>(It.IsAny<IGetApiRequest>()))
            .ReturnsAsync(new ApiResponse<GetCandidateResponse>(null, HttpStatusCode.InternalServerError, "error"));

        // Act
        Func<Task> act = async () => await handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ApiResponseException>();
    }

    private static void SetUpCandidate(Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient, GetCandidateResponse candidate)
    {
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetCandidateResponse>(It.Is<GetCandidateRequest>(r => r.CandidateId == candidate.Id)))
            .ReturnsAsync(new ApiResponse<GetCandidateResponse>(candidate, HttpStatusCode.OK, string.Empty));
    }
}
