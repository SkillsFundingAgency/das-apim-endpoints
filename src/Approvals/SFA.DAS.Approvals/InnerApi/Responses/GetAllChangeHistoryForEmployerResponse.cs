using System;
using System.Collections.Generic;

namespace SFA.DAS.Approvals.InnerApi.Responses;

public class GetAllChangeHistoryForEmployerResponse
{
    public IEnumerable<GetChangeHistoryItem> ChangeHistory { get; set; }
    public int TotalNumberOfRecords { get; set; }
    public int TotalChangeHistory { get; set; }
    public DateTime? AvailableFrom { get; set; }
    public int PageNumber { get; set; }
    public CommitmentsV2Api.Responses.GetAllChangeHistoryForEmployerFilterValuesResponse ChangeHistoryFiltersValue { get; set; }
}