using SFA.DAS.EmployerCommitmentsV2.Enums;

namespace SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;

public class GetAllChangeHistoryRequest
{
    private int _pageNumber = 1;
    private int _pageSize = Constants.ChangeHistory.NumberOfChangesPerPage;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value > 0 ? value : Constants.ChangeHistory.NumberOfChangesPerPage;
    }

    public int PageNumber
    {
        get => _pageNumber;
        set => _pageNumber = value > 0 ? value : 1;
    }

    public string AccountHashedId { get; set; }
    public string SortField { get; set; }
    public bool ReverseSort { get; set; }
    public string SearchTerm { get; set; }
    public string SelectedProvider { get; set; }
    public LearningChangeType? SelectedDecision { get; set; }
    public bool FromSearch { get; set; }
}