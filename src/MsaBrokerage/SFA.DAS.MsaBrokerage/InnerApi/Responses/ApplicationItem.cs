using System;
using System.Text.Json.Serialization;

namespace SFA.DAS.MsaBrokerage.InnerApi.Responses;

public class ApplicationItem
{
    public Guid Id { get; set; }
    public Guid CandidateId { get; set; }
    public string VacancyReference { get; set; }

    [JsonConverter(typeof(ApplicationStatusJsonConverter))]
    public string Status { get; set; }

    public DateTime CreatedDate { get; set; }
    public DateTime? SubmittedDate { get; set; }
    public DateTime? ResponseDate { get; set; }
}
