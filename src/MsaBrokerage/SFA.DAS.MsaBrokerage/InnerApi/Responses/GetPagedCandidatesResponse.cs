using System;
using System.Collections.Generic;

namespace SFA.DAS.MsaBrokerage.InnerApi.Responses;

public class GetPagedCandidatesResponse
{
    public List<CandidateItem> Candidates { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

public class CandidateItem
{
    public Guid Id { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public DateTime CreatedOn { get; set; }
}
