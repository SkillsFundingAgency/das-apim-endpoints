using MediatR;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetVacanciesByUkprn;

public record GetVacanciesByUkprnQuery(
    int Ukprn,
    int Page = 1,
    int PageSize = 25,
    VacancySortColumn? SortColumn = null,
    SortOrder SortOrder = SortOrder.Desc,
    FilteringOptions FilterBy = FilteringOptions.All,
    string SearchTerm = "") : IRequest<GetVacanciesByUkprnQueryResult>;