using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SFA.DAS.MsaBrokerage.InnerApi.Responses;

public class PostGetLiveVacanciesByReferenceResponse
{
    public List<LiveVacancyItem> ApprenticeshipVacancies { get; set; } = [];
}

public class LiveVacancyItem
{
    public string VacancyReference { get; set; }
    public string EmployerName { get; set; }
    public int CourseId { get; set; }
}

public class ClosedVacancyItem
{
    [JsonPropertyName("vacancyReference")]
    public long VacancyReference { get; set; }
    public string EmployerName { get; set; }
    public string ProgrammeId { get; set; }
}
