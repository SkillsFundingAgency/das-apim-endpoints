using System.Collections.Generic;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetDashboardVacanciesCountByAccountId;

public record GetDashboardVacanciesCountByAccountIdQuery(long AccountId,
    int PageNumber = 1,
    int PageSize = 25,
    string SortColumn = "CreatedDate",
    bool IsAscending = false,
    List<ApplicationReviewStatus> Status = null) : IRequest<GetDashboardVacanciesCountByAccountIdQueryResult>;
