using System.Collections.Generic;
using Microsoft.AspNetCore.WebUtilities;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAllChangeHistoryEmployer;
using SFA.DAS.Approvals.Enums;

namespace SFA.DAS.Approvals.InnerApi.CommitmentsV2Api.Requests;

public class GetAllChangeHistoryForEmployerRequest(long accountId, GetAllChangeHistoryForEmployerQuery request) : IGetApiRequest
{
    public long AccountId { get; set; } = accountId;

    public int PageNumber { get; set; } = request.PageNumber;

    public int PageItemCount { get; set; } = request.PageItemCount;

    public string SortField { get; set; } = request.SortField;

    public bool ReverseSort { get; set; } = request.ReverseSort;

    public string SearchTerm { get; set; } = request.SearchTerm;

    public long? SelectedProviderUkprn { get; set; } = request.SelectedProviderUkprn;

    public LearningChangeType? SelectedDecision { get; set; } = request.SelectedDecision;

    public string GetUrl => QueryHelpers.AddQueryString($"api/change-history/employer/{AccountId}/change-history", CreateFilterQuery(this));

    private static Dictionary<string, string> CreateFilterQuery(GetAllChangeHistoryForEmployerRequest request)
    {
        var queryParameters = new Dictionary<string, string>();

        if (request.PageNumber > 0)
            queryParameters.Add("pageNumber", request.PageNumber.ToString());

        if (request.PageItemCount > 0)
            queryParameters.Add("pageItemCount", request.PageItemCount.ToString());

        if (!string.IsNullOrEmpty(request.SortField))
            queryParameters.Add("sortField", request.SortField);

        if (request.ReverseSort)
            queryParameters.Add("reverseSort", request.ReverseSort.ToString().ToLower());

        if (!string.IsNullOrEmpty(request.SearchTerm))
            queryParameters.Add("searchTerm", request.SearchTerm);

        if (request.SelectedProviderUkprn.HasValue)
            queryParameters.Add("selectedProviderUkprn", request.SelectedProviderUkprn.Value.ToString());

        if (request.SelectedDecision.HasValue)
            queryParameters.Add("selectedDecision", request.SelectedDecision.Value.ToString());

        return queryParameters;
    }
}
