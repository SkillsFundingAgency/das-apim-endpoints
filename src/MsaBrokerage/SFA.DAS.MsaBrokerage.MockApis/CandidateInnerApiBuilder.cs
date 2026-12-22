using System;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace SFA.DAS.MsaBrokerage.MockApis;

[ExcludeFromCodeCoverage]
public class CandidateInnerApiBuilder
{
    public static readonly Guid FakeCandidateId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private const string LiveVacancyReference = "VAC1000000001";
    private const string ClosedVacancyReference = "VAC1000000002";
    private const int LiveVacancyLarsCode = 91;
    private const string ClosedVacancyLarsCode = "274";

    private const string ApplicationsJson = """
        [
          {
            "id": "22222222-2222-2222-2222-222222222222",
            "candidateId": "11111111-1111-1111-1111-111111111111",
            "vacancyReference": "VAC1000000001",
            "status": "UnSuccessful",
            "createdDate": "2026-02-01T10:00:00",
            "submittedDate": "2026-02-02T10:00:00",
            "responseDate": "2026-02-20T10:00:00"
          },
          {
            "id": "33333333-3333-3333-3333-333333333333",
            "candidateId": "11111111-1111-1111-1111-111111111111",
            "vacancyReference": "VAC1000000002",
            "status": "Successful",
            "createdDate": "2026-03-01T10:00:00",
            "submittedDate": null,
            "responseDate": "2026-03-15T10:00:00"
          }
        ]
        """;

    private const string CandidateFieldsJson = """
          "id": "11111111-1111-1111-1111-111111111111",
          "firstName": "Test",
          "lastName": "Applicant",
          "email": "test.applicant@example.com",
          "phoneNumber": "00000000000",
          "dateOfBirth": "2004-01-01T00:00:00",
          "createdOn": "2026-01-01T09:00:00",
          "address": {
            "addressLine1": "1 Example Street",
            "addressLine2": null,
            "town": "Example Town",
            "county": null,
            "postcode": "AB1 2CD"
          }
        """;

    private readonly WireMockServer _server;

    private CandidateInnerApiBuilder(int port, bool ssl)
    {
        _server = WireMockServer.StartWithAdminInterface(port, ssl);
    }

    public static CandidateInnerApiBuilder Create(int port)
    {
        return new CandidateInnerApiBuilder(port, false);
    }

    public WireMockServer Build()
    {
        Console.WriteLine($"Inner Fake Apis Running ({_server.Urls[0]})");
        return _server;
    }

    public CandidateInnerApiBuilder WithPing()
    {
        _server
            .Given(Request.Create().WithPath("/ping").UsingGet())
            .RespondWith(Response.Create().WithStatusCode((int)HttpStatusCode.OK));

        return this;
    }

    public CandidateInnerApiBuilder WithPagedCandidates()
    {
        return WithJson("/api/candidates", "GET", $$"""
            {
              "candidates": [
                {
                  {{CandidateFieldsJson}}
                }
              ],
              "totalCount": 1,
              "pageIndex": 1,
              "pageSize": 50,
              "totalPages": 1
            }
            """);
    }

    public CandidateInnerApiBuilder WithCandidate()
    {
        return WithJson($"/api/candidates/{FakeCandidateId}", "GET", $$"""
            {
              {{CandidateFieldsJson}},
              "status": 1
            }
            """);
    }

    public CandidateInnerApiBuilder WithCandidateApplications()
    {
        return WithJson($"/api/candidates/{FakeCandidateId}/applications", "GET", $$"""
            {
              "applications": {{ApplicationsJson}}
            }
            """);
    }

    public CandidateInnerApiBuilder WithPagedApplications()
    {
        return WithJson("/api/applications", "GET", $$"""
            {
              "applications": {{ApplicationsJson}},
              "totalCount": 2,
              "pageIndex": 1,
              "pageSize": 100,
              "totalPages": 1
            }
            """);
    }

    public CandidateInnerApiBuilder WithLiveVacancies()
    {
        return WithJson("/api/vacancies", "POST", $$"""
            {
              "apprenticeshipVacancies": [
                {
                  "vacancyReference": "{{LiveVacancyReference}}",
                  "employerName": "Example Employer Ltd",
                  "courseId": {{LiveVacancyLarsCode}}
                }
              ]
            }
            """);
    }

    public CandidateInnerApiBuilder WithClosedVacancies()
    {
        return WithJson("/api/vacancies/closed", "POST", $$"""
            [
              {
                "vacancyReference": {{ClosedVacancyReference.Substring(3)}},
                "employerName": "Sample Company plc",
                "programmeId": "{{ClosedVacancyLarsCode}}"
              }
            ]
            """);
    }

    public CandidateInnerApiBuilder WithCourseLookups()
    {
        WithJson($"/api/courses/lookup/{LiveVacancyLarsCode}", "GET", $$"""
            { "larsCode": "{{LiveVacancyLarsCode}}", "title": "Software developer", "learningType": "Apprenticeship", "courseType": "Apprenticeship" }
            """);

        return WithJson($"/api/courses/lookup/{ClosedVacancyLarsCode}", "GET", $$"""
            { "larsCode": "{{ClosedVacancyLarsCode}}", "title": "Data technician", "learningType": "Apprenticeship", "courseType": "Apprenticeship" }
            """);
    }

    private CandidateInnerApiBuilder WithJson(string path, string method, string body)
    {
        _server
            .Given(Request.Create().WithPath(path).UsingMethod(method))
            .RespondWith(Response.Create()
                .WithStatusCode((int)HttpStatusCode.OK)
                .WithHeader("Content-Type", "application/json")
                .WithBody(body));

        return this;
    }
}
