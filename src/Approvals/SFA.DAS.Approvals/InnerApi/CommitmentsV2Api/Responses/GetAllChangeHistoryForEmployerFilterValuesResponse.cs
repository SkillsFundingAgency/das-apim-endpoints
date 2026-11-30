using System.Collections.Generic;

namespace SFA.DAS.Approvals.InnerApi.CommitmentsV2Api.Responses;

public class GetAllChangeHistoryForEmployerFilterValuesResponse
{
    public IEnumerable<string> ProviderNames { get; set; }
}