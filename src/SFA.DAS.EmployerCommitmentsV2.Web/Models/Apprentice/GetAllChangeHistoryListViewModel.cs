using SFA.DAS.EmployerCommitmentsV2.Enums;

namespace SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;

public class GetAllChangeHistoryListViewModel
{
    public const string HeaderClassName = "das-table__sort";

    public List<GetAllChangeHistoryViewModel> ChangeHistory { get; set; } = [];
    public string AccountHashedId { get; set; }
    public DateTime? AvailableFrom { get; set; }
    public bool ShowAvailableFrom => AvailableFrom.HasValue;
    public GetAllChangeHistoryFilterModel FilterModel { get; set; }

    public string SortedByHeaderClassName
    {
        get
        {
            var sortedByHeaderClassName = HeaderClassName;

            if (FilterModel?.ReverseSort == true)
            {
                sortedByHeaderClassName += " das-table__sort--desc";
            }
            else
            {
                sortedByHeaderClassName += " das-table__sort--asc";
            }

            return sortedByHeaderClassName;
        }
    }

    public bool IsSortedBy(string sortField) =>
        !string.IsNullOrEmpty(FilterModel?.SortField)
        && string.Equals(FilterModel.SortField, sortField, StringComparison.OrdinalIgnoreCase);

    public string GetSortHeaderClass(string sortField) =>
        IsSortedBy(sortField) ? SortedByHeaderClassName : HeaderClassName;

    public string AriaSortValue => FilterModel?.ReverseSort == true ? "descending" : "ascending";

    private const string AppliedDateSortField = "AppliedDate";

    public string AriaSortHelp => IsSortedBy(AppliedDateSortField)
        ? (FilterModel.ReverseSort ? "newest first" : "oldest first")
        : (FilterModel?.ReverseSort == true ? "Z to A" : "A to Z");

    public string GetAriaSort(string sortField) => IsSortedBy(sortField) ? AriaSortValue : null;
}

public class GetAllChangeHistoryViewModel
{
    public DateTime AppliedDate { get; set; }
    public string Description { get; set; }
    public LearningChangeType ChangeType { get; set; }
    public Guid Id { get; set; }
    public string LearnerName { get; set; }
    public string ProviderName { get; set; }
}