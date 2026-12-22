using System.Collections.Generic;

namespace SFA.DAS.MsaBrokerage.InnerApi.Responses;

public class GetPagedApplicationsResponse
{
    public List<ApplicationItem> Applications { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}
