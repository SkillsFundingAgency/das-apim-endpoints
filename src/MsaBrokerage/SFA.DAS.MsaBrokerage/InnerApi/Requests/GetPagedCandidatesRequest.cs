using System;
using System.Globalization;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.MsaBrokerage.InnerApi.Requests;

public class GetPagedCandidatesRequest(DateTime? addedSince, int pageNumber, int pageSize) : IGetApiRequest
{
    public DateTime? AddedSince { get; } = addedSince;
    public int PageNumber { get; } = pageNumber;
    public int PageSize { get; } = pageSize;

    public string GetUrl
    {
        get
        {
            var url = $"api/candidates?pageNumber={PageNumber}&pageSize={PageSize}";
            if (AddedSince.HasValue)
            {
                var formatted = AddedSince.Value.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
                url += $"&addedSince={Uri.EscapeDataString(formatted)}";
            }
            return url;
        }
    }
}
