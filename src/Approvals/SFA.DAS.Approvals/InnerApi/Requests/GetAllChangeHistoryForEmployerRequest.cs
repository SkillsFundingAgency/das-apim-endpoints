using SFA.DAS.Approvals.Enums;

namespace SFA.DAS.Approvals.InnerApi.Requests;

public class GetAllChangeHistoryForEmployerRequest
{
    public long AccountId { get; set; }
    public int PageNumber { get; set; }
    public int PageItemCount { get; set; }
    public string SortField { get; set; }
    public bool ReverseSort { get; set; }
    public string SearchTerm { get; set; }
    public string SelectedProvider { get; set; }
    public LearningChangeType? SelectedDecision { get; set; }
}