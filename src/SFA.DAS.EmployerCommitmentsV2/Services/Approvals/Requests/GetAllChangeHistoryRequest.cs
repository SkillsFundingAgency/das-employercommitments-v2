using Microsoft.AspNetCore.WebUtilities;
using SFA.DAS.EmployerCommitmentsV2.Enums;

namespace SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Requests;
public class GetAllChangeHistoryRequest(long accountId, int pageNumber, int pageItemCount, string sortField, bool reverseSort, string searchTerm, long? selectedProviderUkprn, LearningChangeType? selectedDecision)
{
    public long AccountId { get; set; } = accountId;
    public int PageNumber { get; set; } = pageNumber;
    public int PageItemCount { get; set; } = pageItemCount;
    public string SortField { get; set; } = sortField;
    public bool ReverseSort { get; set; } = reverseSort;
    public string SearchTerm { get; set; } = searchTerm;
    public long? SelectedProviderUkprn { get; set; } = selectedProviderUkprn;
    public LearningChangeType? SelectedDecision { get; set; } = selectedDecision;
    public string GetUrl => QueryHelpers.AddQueryString($"employer/{AccountId}/apprentices/change-history", CreateFilterQuery(this));

    private static Dictionary<string, string> CreateFilterQuery(GetAllChangeHistoryRequest request)
    {
        var queryParameters = new Dictionary<string, string>();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            queryParameters.Add("searchTerm", request.SearchTerm.Trim());

        if (request.PageNumber > 0)
            queryParameters.Add("pageNumber", request.PageNumber.ToString());

        if (request.PageItemCount > 0)
            queryParameters.Add("pageItemCount", request.PageItemCount.ToString());

        if (!string.IsNullOrEmpty(request.SortField))
            queryParameters.Add("sortField", request.SortField);

        if (request.ReverseSort)
            queryParameters.Add("reverseSort", request.ReverseSort.ToString().ToLower());

        if (request.SelectedProviderUkprn.HasValue)
            queryParameters.Add("selectedProviderUkprn", request.SelectedProviderUkprn.Value.ToString());

        if (request.SelectedDecision.HasValue)
            queryParameters.Add("selectedDecision", request.SelectedDecision.Value.ToString());

        return queryParameters;
    }
}

