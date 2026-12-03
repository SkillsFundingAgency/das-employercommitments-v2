using Microsoft.AspNetCore.Html;
using SFA.DAS.CommitmentsV2.Shared.Extensions;
using SFA.DAS.CommitmentsV2.Types;
using SFA.DAS.EmployerCommitmentsV2.Web.Extensions;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Shared;
using AlertType = SFA.DAS.EmployerCommitmentsV2.Enums;
namespace SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;

public class ApprenticesFilterModel : IFilterModel
{
    public string AccountHashedId { get; set; }
    public int PageNumber { get; set; } = 1;
    public string SearchTerm { get; set; }
    public string SelectedProvider { get; set; }
    public string SelectedCourse { get; set; }
    public ApprenticeshipStatus? SelectedStatus { get; set; }
    public DateTime? SelectedEndDate { get; set; }
    public AlertType.Alerts? SelectedAlert { get; set; }
    public ConfirmationStatus? SelectedApprenticeConfirmation { get; set; }

    public string SortField { get; set; }
    public bool ReverseSort { get; set; }

    public IEnumerable<string> ProviderFilters { get; set; } = new List<string>();
    public IEnumerable<string> CourseFilters { get; set; } = new List<string>();
    public IEnumerable<ApprenticeshipStatus> StatusFilters { get; set; } = new List<ApprenticeshipStatus>();
    public IEnumerable<DateTime> EndDateFilters { get; set; } = new List<DateTime>();
    public IEnumerable<AlertType.Alerts> AlertFilters { get; set; } = new List<AlertType.Alerts>();
    public IEnumerable<ConfirmationStatus> ApprenticeConfirmationFilters =>
        Enum.GetValues(typeof(ConfirmationStatus)).Cast<ConfirmationStatus>().ToList();

    private const int PageSize = Constants.ApprenticesSearch.NumberOfApprenticesPerSearchPage;
    public int PagedRecordsFrom => TotalNumberOfApprenticeshipsFound == 0 ? 0 : (PageNumber - 1) * PageSize + 1;
    public int PagedRecordsTo {
        get
        {
            var potentialValue = PageNumber * PageSize;
            return TotalNumberOfApprenticeshipsFound < potentialValue ? TotalNumberOfApprenticeshipsFound: potentialValue;
        }
    }
    public bool ShowSearch => TotalNumberOfApprenticeships >= Constants.ApprenticesSearch.NumberOfApprenticesRequiredForSearch;

    public bool SearchOrFiltersApplied => !string.IsNullOrWhiteSpace(SearchTerm)
                                          || !string.IsNullOrWhiteSpace(SelectedProvider)
                                          || !string.IsNullOrWhiteSpace(SelectedCourse)
                                          || SelectedStatus.HasValue
                                          || SelectedEndDate.HasValue
                                          || SelectedAlert.HasValue
                                          || SelectedApprenticeConfirmation.HasValue;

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

        if (!string.IsNullOrWhiteSpace(SelectedCourse))
        {
            filters.Add(WebUtility.HtmlEncode(SelectedCourse));
        }

        if (SelectedStatus.HasValue)
        {
            filters.Add(SelectedStatus.Value.GetDescription());
        }

        if (SelectedEndDate.HasValue)
        {
            filters.Add(SelectedEndDate.Value.ToGdsFormatWithoutDay());
        }

        if (SelectedAlert.HasValue)
        {
            filters.Add(SelectedAlert.Value.GetDescription());
        }

        if (SelectedApprenticeConfirmation.HasValue)
        {
            filters.Add(WebUtility.HtmlEncode(SelectedApprenticeConfirmation.Value.GetDescription()));
        }

        return filters;
    }

    public int TotalNumberOfApprenticeships { get; set; }
    public int TotalNumberOfApprenticeshipsFound { get; set; }
    public int TotalNumberOfApprenticeshipsWithAlertsFound { get; set; }
        
    public IEnumerable<PageLink> PageLinks => PaginationHelper.BuildPageLinks(PageNumber, PaginationHelper.GetTotalPages(TotalNumberOfApprenticeshipsFound, PageSize), BuildPagedRouteData);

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

        if (!string.IsNullOrWhiteSpace(SelectedCourse))
        {
            routeData.Add(nameof(SelectedCourse), SelectedCourse);
        }

        if (SelectedStatus.HasValue)
        {
            routeData.Add(nameof(SelectedStatus), SelectedStatus.Value.ToString());
        }
            
        if (SelectedEndDate.HasValue)
        {
            routeData.Add(nameof(SelectedEndDate), SelectedEndDate.Value.ToString("yyyy-MM-dd"));
        }

        if (SelectedAlert.HasValue)
        {
            routeData.Add(nameof(SelectedAlert), SelectedAlert.Value.ToString());
        }

        if (SelectedApprenticeConfirmation.HasValue)
        {
            routeData.Add(nameof(SelectedApprenticeConfirmation), SelectedApprenticeConfirmation.Value.ToString());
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