using System.Collections.Generic;
using System.Linq;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetVacanciesByAccountId;

public record GetVacanciesByAccountIdQueryResult
{
    public PageInfo PageInfo { get; set; }
    public List<VacancySummary> VacancySummaries { get; set; }

    public static GetVacanciesByAccountIdQueryResult FromResponses(PagedResponseOfVacancySummary source)
    {
        if (source is null) return new GetVacanciesByAccountIdQueryResult
        {
            PageInfo = new PageInfo(),
            VacancySummaries = []
        };

        return new GetVacanciesByAccountIdQueryResult
        {
            PageInfo = source.PageInfo,
            VacancySummaries = source.Items?.ToList(),
        };
    }
}