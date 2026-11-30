using Microsoft.AspNetCore.Html;
using SFA.DAS.EmployerCommitmentsV2.Enums;
using SFA.DAS.EmployerCommitmentsV2.Web.Extensions;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Shared;

namespace SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;
public class GetAllChangeHistoryFilterModel : IFilterModel
{
    public string AccountHashedId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public string SearchTerm { get; set; }
    public string SelectedProvider { get; set; }
    public LearningChangeType? SelectedDecision { get; set; }
    public int TotalChangeHistory { get; set; }
    
    public string SortField { get; set; }
    public bool ReverseSort { get; set; }

    public IEnumerable<string> ProviderFilters { get; set; } = new List<string>();
    public IEnumerable<LearningChangeType> DecisionFilters { get; set; } = new List<LearningChangeType>();

    public bool HasNoChangeHistory => TotalChangeHistory == 0;
    public bool HasNoFilteredResults => TotalChangeHistory > 0 && TotalCount == 0;


    public bool SearchOrFiltersApplied => !string.IsNullOrWhiteSpace(SearchTerm)
                                          || !string.IsNullOrWhiteSpace(SelectedProvider)
                                          || SelectedDecision.HasValue;
    public HtmlString FiltersUsedMessage => this.GetFiltersUsedMessage();

    public IList<string> GetUsedFilters()
    {
        var filters = new List<string>();
        if (!string.IsNullOrWhiteSpace(SearchTerm))
        {
            filters.Add($"‘{WebUtility.HtmlEncode(SearchTerm)}’");
        }

        if (!string.IsNullOrWhiteSpace(SelectedProvider))
        {
            filters.Add(WebUtility.HtmlEncode(SelectedProvider));
        }

        if (SelectedDecision.HasValue)
        {
            filters.Add(WebUtility.HtmlEncode(SelectedDecision.Value.GetFilterLabel()));
        }

        return filters;
    }

    public int TotalPages => PaginationHelper.GetTotalPages(TotalCount, PageSize);
    public bool ShowPageLinks => TotalPages > 1;
    public int PagedRecordsFrom => TotalCount == 0 ? 0 : (PageNumber - 1) * PageSize + 1;
    public int PagedRecordsTo => Math.Min(PageNumber * PageSize, TotalCount);

    public IEnumerable<PageLink> PageLinks => PaginationHelper.BuildPageLinks(PageNumber, TotalPages, BuildPagedRouteData);

    public int TotalNumberOfHistoryRecordsFound { get; set; }

    public Dictionary<string, string> RouteData => BuildRouteData();

    private Dictionary<string, string> BuildRouteData()
    {
        var routeData = new Dictionary<string, string> { { nameof(AccountHashedId), AccountHashedId } };

        if (!string.IsNullOrWhiteSpace(SearchTerm))
        {
            routeData.Add(nameof(SearchTerm), SearchTerm);
        }

        if (!string.IsNullOrWhiteSpace(SelectedProvider))
        {
            routeData.Add(nameof(SelectedProvider), SelectedProvider);
        }

        if (SelectedDecision.HasValue)
        {
            routeData.Add(nameof(SelectedDecision), SelectedDecision.Value.ToString());
        }

        if (PageSize > 0)
        {
            routeData.Add(nameof(PageSize), PageSize.ToString());
        }

        return routeData;
    }

    private Dictionary<string, string> BuildPagedRouteData(int pageNumber)
    {
        var routeData = BuildRouteData();

        routeData.Add(nameof(PageNumber), pageNumber.ToString());

        if (!string.IsNullOrEmpty(SortField))
        {
            routeData.Add(nameof(SortField), SortField);

            routeData.Add(nameof(ReverseSort), ReverseSort.ToString());
        }

        return routeData;
    }

    public Dictionary<string, string> BuildSortRouteData(string sortField)
    {
        var routeData = BuildRouteData();

        var reverseSort = !string.IsNullOrEmpty(SortField)
                          && SortField.ToLower() == sortField.ToLower()
                          && !ReverseSort;
        routeData.Add(nameof(ReverseSort), reverseSort.ToString());
        routeData.Add(nameof(SortField), sortField);

        return routeData;
    }
}
