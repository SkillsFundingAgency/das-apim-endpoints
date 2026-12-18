using System;
using System.Collections.Generic;

namespace SFA.DAS.MsaBrokerage.Api.Models;

public static class ApplicantLinks
{
    public const string ApplicantsPath = "apprenticeship/applicants";
    public const string GatewayPath = "/msabrokerage";

    public static List<LinkResponse> For(Guid applicantId)
    {
        var self = $"{GatewayPath}/{ApplicantsPath}/{applicantId}";

        return
        [
            new LinkResponse { Href = self, Rel = "self", Method = "GET" },
            new LinkResponse { Href = $"{self}/addresses", Rel = "addresses", Method = "GET" },
            new LinkResponse { Href = $"{self}/applications", Rel = "applications", Method = "GET" }
        ];
    }
}
