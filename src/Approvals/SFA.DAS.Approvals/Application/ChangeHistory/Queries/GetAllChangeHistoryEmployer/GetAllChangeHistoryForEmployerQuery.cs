using MediatR;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAll;
using SFA.DAS.Approvals.Enums;

namespace SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAllChangeHistoryEmployer;

public class GetAllChangeHistoryForEmployerQuery : IRequest<GetAllChangeHistoryForEmployerQueryResult>
{
    public long AccountId { get; set; }
    public int PageNumber { get; set; }
    public int PageItemCount { get; set; }
    public string SortField { get; set; }
    public bool ReverseSort { get; set; }
    public string SearchTerm { get; set; }
    public long? SelectedProviderUkprn { get; set; }
    public LearningChangeType? SelectedDecision { get; set; }
}