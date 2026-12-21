using System.Collections.Generic;
using System.Linq;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Queries.GetVacanciesByUkprn;

public record GetVacanciesByUkprnQueryResult
{
    public PageInfo PageInfo { get; set; }
    public List<VacancySummary> VacancySummaries { get; set; }

    public static GetVacanciesByUkprnQueryResult FromResponses(
        PagedResponseOfVacancySummary source)
    {
        if (source is null) return new GetVacanciesByUkprnQueryResult
        {
            PageInfo = new PageInfo(),
            VacancySummaries = []
        };

        return new GetVacanciesByUkprnQueryResult
        {
            PageInfo = source.PageInfo,
            VacancySummaries = source.Items?.ToList(),
        };
    }
}