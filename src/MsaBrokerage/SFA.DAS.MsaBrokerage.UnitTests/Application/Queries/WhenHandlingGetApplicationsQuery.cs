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
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplications;
using SFA.DAS.MsaBrokerage.InnerApi.Requests;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;
using SFA.DAS.MsaBrokerage.Models;
using SFA.DAS.MsaBrokerage.Services;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.MsaBrokerage.UnitTests.Application.Queries;

public class WhenHandlingGetApplicationsQuery
{
    [Test, MoqAutoData]
    public async Task Then_The_Applications_Are_Got_And_Given_Vacancy_Details(
        GetApplicationsQuery query,
        GetPagedApplicationsResponse apiResponse,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        [Frozen] Mock<IVacancyDetailsService> vacancyDetailsService,
        GetApplicationsQueryHandler handler)
    {
        // Arrange
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetPagedApplicationsResponse>(
                It.Is<GetPagedApplicationsRequest>(r =>
                    r.AddedAfter == query.AddedFromDate &&
                    r.PageNumber == query.PageNumber &&
                    r.PageSize == query.PageSize)))
            .ReturnsAsync(new ApiResponse<GetPagedApplicationsResponse>(apiResponse, HttpStatusCode.OK, string.Empty));

        // Act
        var actual = await handler.Handle(query, CancellationToken.None);

        // Assert
        actual.PageNumber.Should().Be(query.PageNumber);
        actual.TotalCount.Should().Be(apiResponse.TotalCount);
        actual.Applications.Select(a => a.Id).Should().BeEquivalentTo(apiResponse.Applications.Select(a => a.Id));
        actual.Applications.Select(a => a.CandidateId).Should().BeEquivalentTo(apiResponse.Applications.Select(a => a.CandidateId));
        vacancyDetailsService.Verify(x => x.AddVacancyDetails(It.IsAny<IEnumerable<CandidateApplication>>()), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_An_Exception_Is_Thrown_If_The_Api_Call_Fails(
        GetApplicationsQuery query,
        [Frozen] Mock<ICandidateApiClient<CandidateApiConfiguration>> candidateApiClient,
        GetApplicationsQueryHandler handler)
    {
        // Arrange
        candidateApiClient
            .Setup(x => x.GetWithResponseCode<GetPagedApplicationsResponse>(It.IsAny<IGetApiRequest>()))
            .ReturnsAsync(new ApiResponse<GetPagedApplicationsResponse>(null, HttpStatusCode.InternalServerError, "error"));

        // Act
        Func<Task> act = async () => await handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ApiResponseException>();
    }
}
