using System.Collections.Generic;
using SFA.DAS.Approvals.InnerApi.CommitmentsV2Api.Responses;

namespace SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAllChangeHistoryEmployer;

public class GetAllChangeHistoryForEmployerFilterValuesQueryResult
{
    public IEnumerable<ChangeHistoryProvider> Providers { get; set; }
}