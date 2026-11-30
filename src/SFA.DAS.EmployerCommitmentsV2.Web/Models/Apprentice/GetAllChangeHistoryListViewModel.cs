using SFA.DAS.EmployerCommitmentsV2.Enums;

namespace SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;

public class GetAllChangeHistoryListViewModel
{
    public const string HeaderClassName = "das-table__sort";

    public List<GetAllChangeHistoryViewModel> ChangeHistory { get; set; } = [];
    public string AccountHashedId { get; set; }
    public DateTime? AvailableFrom { get; set; }
    public bool ShowAvailableFrom => AvailableFrom.HasValue;
    public string SortedByHeaderClassName { get; set; }
    public GetAllChangeHistoryFilterModel FilterModel { get; set; }
    
    public void SortedByHeader()
    {
        SortedByHeaderClassName += HeaderClassName;
        if (FilterModel.ReverseSort)
        {
            SortedByHeaderClassName += " das-table__sort--desc";
        }
        else 
        {
            SortedByHeaderClassName += " das-table__sort--asc";
        }
    }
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