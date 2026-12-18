using System;
using System.Collections.Generic;
using AutoFixture.NUnit3;
using FluentAssertions;
using NUnit.Framework;
using SFA.DAS.MsaBrokerage.InnerApi.Requests;

namespace SFA.DAS.MsaBrokerage.UnitTests.InnerApi.Requests;

public class WhenBuildingCandidateApiRequests
{
    [Test]
    public void Then_The_Paged_Candidates_Url_Includes_Paging()
    {
        var request = new GetPagedCandidatesRequest(null, 3, 250);

        request.GetUrl.Should().Be("api/candidates?pageNumber=3&pageSize=250");
    }

    [Test]
    public void Then_The_Paged_Candidates_Url_Includes_AddedSince_When_Supplied()
    {
        var request = new GetPagedCandidatesRequest(new DateTime(2026, 9, 1, 13, 45, 10), 1, 100);

        request.GetUrl.Should().Be("api/candidates?pageNumber=1&pageSize=100&addedSince=2026-09-01T13%3A45%3A10");
    }

    [Test, AutoData]
    public void Then_The_Candidate_Url_Is_Correctly_Built(Guid candidateId)
    {
        var request = new GetCandidateRequest(candidateId);

        request.GetUrl.Should().Be($"api/candidates/{candidateId}");
    }

    [Test, AutoData]
    public void Then_The_Candidate_Applications_Url_Is_Correctly_Built(Guid candidateId)
    {
        var request = new GetCandidateApplicationsRequest(candidateId);

        request.GetUrl.Should().Be($"api/candidates/{candidateId}/applications");
    }

    [Test]
    public void Then_The_Paged_Applications_Url_Includes_Paging()
    {
        var request = new GetPagedApplicationsRequest(null, 2, 50);

        request.GetUrl.Should().Be("api/applications?pageNumber=2&pageSize=50");
    }

    [Test]
    public void Then_The_Paged_Applications_Url_Includes_AddedAfter_When_Supplied()
    {
        var request = new GetPagedApplicationsRequest(new DateTime(2026, 3, 1), 1, 100);

        request.GetUrl.Should().Be("api/applications?pageNumber=1&pageSize=100&addedAfter=2026-03-01T00%3A00%3A00");
    }

    [Test]
    public void Then_The_Live_Vacancies_Request_Is_Correctly_Built()
    {
        var body = new PostGetLiveVacanciesByReferenceRequestBody { VacancyReferences = ["VAC1000000001"] };

        var request = new PostGetLiveVacanciesByReferenceRequest(body);

        request.PostUrl.Should().Be("/api/vacancies");
        request.Version.Should().Be("2.0");
        request.Data.Should().BeSameAs(body);
    }

    [Test]
    public void Then_The_Closed_Vacancies_Request_Is_Correctly_Built()
    {
        var body = new PostGetClosedVacanciesByReferenceRequestBody { VacancyReferences = new List<long> { 1000000001 } };

        var request = new PostGetClosedVacanciesByReferenceRequest(body);

        request.PostUrl.Should().Be("api/vacancies/closed");
        request.Data.Should().BeSameAs(body);
    }
}
