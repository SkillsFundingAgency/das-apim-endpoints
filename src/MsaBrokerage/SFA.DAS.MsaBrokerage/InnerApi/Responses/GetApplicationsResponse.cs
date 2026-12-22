using System.Collections.Generic;

namespace SFA.DAS.MsaBrokerage.InnerApi.Responses;

public class GetApplicationsResponse
{
    public List<ApplicationItem> Applications { get; set; } = [];
}
