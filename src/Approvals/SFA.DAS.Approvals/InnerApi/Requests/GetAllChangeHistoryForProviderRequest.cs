using SFA.DAS.Apim.Shared.Interfaces;
using System.Net;

namespace SFA.DAS.Approvals.InnerApi.Requests;

public class GetAllChangeHistoryForProviderRequest(long providerId, int pageNumber, int pageSize, long? byAccountId = null, byte? byChangeType = null, string searchTerm = null) : IGetApiRequest
{
    public long ProviderId { get; } = providerId;
    public int PageNumber { get; } = pageNumber;
    public int PageSize { get; } = pageSize;
    public long? ByAccountId { get; } = byAccountId;
    public byte? ByChangeType { get; } = byChangeType;
    public string SearchTerm { get; } = WebUtility.UrlEncode(searchTerm);

    public string GetUrl => $"api/change-history/{ProviderId}/Get-all-change-history?pageNumber={PageNumber}&pageSize={PageSize}&byAccountId={ByAccountId}&byChangeType={ByChangeType}&searchTerm={SearchTerm}";
}