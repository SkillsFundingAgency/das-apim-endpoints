using System;
using System.Text.Json;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;

namespace SFA.DAS.MsaBrokerage.UnitTests.TestHelpers;

public static class CandidateResponseBuilder
{
    public const int Completed = 1;
    public const int Deleted = 3;

    public static GetCandidateResponse Build(Guid id, int status = Completed)
    {
        return JsonSerializer.Deserialize<GetCandidateResponse>($$"""
            {
              "id": "{{id}}",
              "firstName": "Test",
              "lastName": "Applicant",
              "email": "test.applicant@example.com",
              "phoneNumber": "00000000000",
              "dateOfBirth": "2004-01-01T00:00:00",
              "createdOn": "2026-01-01T09:00:00",
              "address": { "addressLine1": "1 Example Street", "town": "Example Town", "postcode": "AB1 2CD" },
              "status": {{status}}
            }
            """, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    }
}
