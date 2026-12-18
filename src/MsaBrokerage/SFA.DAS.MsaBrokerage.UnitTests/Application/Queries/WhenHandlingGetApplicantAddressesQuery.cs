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
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicantAddresses;
using SFA.DAS.MsaBrokerage.InnerApi.Requests;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;
using SFA.DAS.MsaBrokerage.UnitTests.TestHelpers;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.MsaBrokerage.UnitTests.Application.Queries;

public class WhenHandlingGetApplicantAddressesQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Address_Is_Returned(
        GetApplicantAddressesQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantAddressesQueryHandler handler)
    {
        // Arrange
        var candidate = CandidateResponseBuilder.Build(query.ApplicantId);
        SetUpCandidate(candidateApiClient, candidate);

        // Act
        var actual = await handler.Handle(query, CancellationToken.None);

        // Assert
        actual.Addresses.Should().ContainSingle();
        actual.Addresses[0].AddressLine1.Should().Be(candidate.Address.AddressLine1);
        actual.Addresses[0].Postcode.Should().Be(candidate.Address.Postcode);
    }

    [Test, MoqAutoData]
    public async Task Then_An_Empty_List_Is_Returned_When_There_Is_No_Address(
        GetApplicantAddressesQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantAddressesQueryHandler handler)
    {
        // Arrange
        var candidate = CandidateResponseBuilder.Build(query.ApplicantId);
        candidate.Address = null;
        SetUpCandidate(candidateApiClient, candidate);

        // Act
        var actual = await handler.Handle(query, CancellationToken.None);

        // Assert
        actual.Should().NotBeNull();
        actual.Addresses.Should().BeEmpty();
    }

    [Test, MoqAutoData]
    public async Task Then_Null_Is_Returned_When_The_Candidate_Is_Not_Found(
        GetApplicantAddressesQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantAddressesQueryHandler handler)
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
        GetApplicantAddressesQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantAddressesQueryHandler handler)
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
        GetApplicantAddressesQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantAddressesQueryHandler handler)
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
