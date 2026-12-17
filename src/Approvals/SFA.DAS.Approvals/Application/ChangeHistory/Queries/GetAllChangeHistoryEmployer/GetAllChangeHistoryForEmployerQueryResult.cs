using System;
using System.Collections.Generic;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAllChangeHistoryEmployer;
using SFA.DAS.Approvals.InnerApi.Responses;

namespace SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAll;

public class GetAllChangeHistoryForEmployerQueryResult
{
    public IEnumerable<GetChangeHistoryItem> ChangeHistory { get; set; }
    public int TotalNumberOfRecords { get; set; }
    public int TotalChangeHistory { get; set; }
    public DateTime? AvailableFrom { get; set; }
    public int PageNumber { get; set; }
    public GetAllChangeHistoryForEmployerFilterValuesQueryResult ChangeHistoryFiltersValue { get; set; }
}