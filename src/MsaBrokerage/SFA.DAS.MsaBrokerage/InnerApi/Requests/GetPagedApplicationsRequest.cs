using System;
using System.Globalization;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.MsaBrokerage.InnerApi.Requests;

public class GetPagedApplicationsRequest(DateTime? addedAfter, int pageNumber, int pageSize) : IGetApiRequest
{
    public DateTime? AddedAfter { get; } = addedAfter;
    public int PageNumber { get; } = pageNumber;
    public int PageSize { get; } = pageSize;

    public string GetUrl
    {
        get
        {
            var url = $"api/applications?pageNumber={PageNumber}&pageSize={PageSize}";
            if (AddedAfter.HasValue)
            {
                var formatted = AddedAfter.Value.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
                url += $"&addedAfter={Uri.EscapeDataString(formatted)}";
            }
            return url;
        }
    }
}
