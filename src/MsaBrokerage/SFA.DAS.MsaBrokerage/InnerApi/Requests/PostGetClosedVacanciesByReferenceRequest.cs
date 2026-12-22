using System.Collections.Generic;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.MsaBrokerage.InnerApi.Requests;

public class PostGetClosedVacanciesByReferenceRequest(PostGetClosedVacanciesByReferenceRequestBody body) : IPostApiRequest
{
    public object Data { get; set; } = body;

    public string PostUrl => "api/vacancies/closed";
}

public class PostGetClosedVacanciesByReferenceRequestBody
{
    public List<long> VacancyReferences { get; set; } = [];
}
