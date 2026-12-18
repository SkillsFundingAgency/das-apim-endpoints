using System;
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
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicants;
using SFA.DAS.MsaBrokerage.InnerApi.Requests;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.MsaBrokerage.UnitTests.Application.Queries;

public class WhenHandlingGetApplicantsQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Page_Of_Applicants_Is_Got_From_The_Candidate_Api(
        GetApplicantsQuery query,
        GetPagedCandidatesResponse apiResponse,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantsQueryHandler handler)
    {
        // Arrange
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetPagedCandidatesResponse>(
                It.Is<GetPagedCandidatesRequest>(r =>
                    r.AddedSince == query.AddedFromDate &&
                    r.PageNumber == query.PageNumber &&
                    r.PageSize == query.PageSize)))
            .ReturnsAsync(new ApiResponse<GetPagedCandidatesResponse>(apiResponse, HttpStatusCode.OK, string.Empty));

        // Act
        var actual = await handler.Handle(query, CancellationToken.None);

        // Assert
        actual.PageNumber.Should().Be(query.PageNumber);
        actual.PageSize.Should().Be(query.PageSize);
        actual.TotalCount.Should().Be(apiResponse.TotalCount);
        actual.Applicants.Select(a => a.Id).Should().BeEquivalentTo(apiResponse.Candidates.Select(c => c.Id));
    }

    [Test, MoqAutoData]
    public async Task Then_An_Empty_Result_Is_Returned_When_The_Body_Is_Empty(
        GetApplicantsQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantsQueryHandler handler)
    {
        // Arrange
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetPagedCandidatesResponse>(It.IsAny<IGetApiRequest>()))
            .ReturnsAsync(new ApiResponse<GetPagedCandidatesResponse>(null, HttpStatusCode.OK, string.Empty));

        // Act
        var actual = await handler.Handle(query, CancellationToken.None);

        // Assert
        actual.Applicants.Should().BeEmpty();
        actual.TotalCount.Should().Be(0);
        actual.PageNumber.Should().Be(query.PageNumber);
    }

    [Test, MoqAutoData]
    public async Task Then_An_Exception_Is_Thrown_If_The_Api_Call_Fails(
        GetApplicantsQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicantsQueryHandler handler)
    {
        // Arrange
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetPagedCandidatesResponse>(It.IsAny<IGetApiRequest>()))
            .ReturnsAsync(new ApiResponse<GetPagedCandidatesResponse>(null, HttpStatusCode.InternalServerError, "error"));

        // Act
        Func<Task> act = async () => await handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ApiResponseException>();
    }
}
