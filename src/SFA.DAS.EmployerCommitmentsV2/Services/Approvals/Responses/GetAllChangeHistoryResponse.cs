namespace SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Responses;

public class GetAllChangeHistoryResponse
{
    public List<GetChangeHistoryItem> ChangeHistory { get; set; } = [];
    public int TotalNumberOfRecords { get; set; }
    public int TotalChangeHistory { get; set; }
    public int PageNumber { get; set; }
    public DateTime? AvailableFrom { get; set; }
    public ChangeHistoryFiltersValue ChangeHistoryFiltersValue { get; set; } = new();
}

public class ChangeHistoryFiltersValue
{
    public List<ChangeHistoryProvider> Providers { get; set; } = [];
}

public class ChangeHistoryProvider
{
    public long Ukprn { get; set; }
    public string Name { get; set; }
}