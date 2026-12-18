using System.Collections.Generic;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.MsaBrokerage.InnerApi.Requests;

public class PostGetLiveVacanciesByReferenceRequest(PostGetLiveVacanciesByReferenceRequestBody body) : IPostApiRequest
{
    public object Data { get; set; } = body;

    public string PostUrl => "/api/vacancies";

    public string Version => "2.0";
}

public class PostGetLiveVacanciesByReferenceRequestBody
{
    public List<string> VacancyReferences { get; set; } = [];
}
