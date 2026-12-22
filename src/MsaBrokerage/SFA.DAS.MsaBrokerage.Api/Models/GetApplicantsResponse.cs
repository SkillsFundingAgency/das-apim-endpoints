using System.Collections.Generic;
using System.Linq;
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicants;
using SFA.DAS.MsaBrokerage.Models;

namespace SFA.DAS.MsaBrokerage.Api.Models;

public class GetApplicantsResponse
{
    public List<ApplicantResponse> Applicants { get; set; } = [];
    public PageInfoResponse PageInfo { get; set; }

    public static GetApplicantsResponse From(GetApplicantsQueryResult source)
    {
        if (source == null) return null;

        return new GetApplicantsResponse
        {
            Applicants = (source.Applicants ?? new List<Candidate>())
                .Select(applicant => ApplicantResponse.From(applicant))
                .ToList(),
            PageInfo = new PageInfoResponse
            {
                Page = source.PageNumber,
                PageSize = source.PageSize,
                TotalItems = source.TotalCount
            }
        };
    }
}
