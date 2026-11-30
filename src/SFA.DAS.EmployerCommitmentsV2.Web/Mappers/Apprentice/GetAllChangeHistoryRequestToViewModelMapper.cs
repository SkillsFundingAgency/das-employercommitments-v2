using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.EmployerCommitmentsV2.Contracts;
using SFA.DAS.EmployerCommitmentsV2.Enums;
using SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Responses;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;
using SFA.DAS.Encoding;

using GetChangeHistoryForEmployerApiRequest = SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Requests.GetAllChangeHistoryRequest;

namespace SFA.DAS.EmployerCommitmentsV2.Web.Mappers.Apprentice;

public class GetAllChangeHistoryRequestToViewModelMapper : IMapper<GetAllChangeHistoryRequest, GetAllChangeHistoryListViewModel>
{
    private readonly IApprovalsApiClient _client;
    private readonly IEncodingService _encodingService;

    public GetAllChangeHistoryRequestToViewModelMapper(
        IApprovalsApiClient client,
        IEncodingService encodingService)
    {
        _client = client;
        _encodingService = encodingService;
    }
    public async Task<GetAllChangeHistoryListViewModel> Map(GetAllChangeHistoryRequest source)
    {
        var pageNumber = Math.Max(source.PageNumber, 1);
        var pageSize = source.PageSize > 0 ? source.PageSize : Constants.ChangeHistory.NumberOfChangesPerPage;
        var decodedAccountId = _encodingService.Decode(source.AccountHashedId, EncodingType.AccountId);

        var request = new GetChangeHistoryForEmployerApiRequest(
            decodedAccountId,
            pageNumber,
            pageSize,
            source.SortField,
            source.ReverseSort,
            source.SearchTerm?.Trim(),
            source.SelectedProvider,
            source.SelectedDecision);

        var changeHistory = await _client.GetChangeHistoryForEmployer(request);

        var allChanges = changeHistory?.ChangeHistory?.ToList() ?? new List<GetChangeHistoryItem>();

        var decisionFilters = Enum.GetValues<LearningChangeType>();

        var filterModel = new GetAllChangeHistoryFilterModel
        {
            AccountHashedId = source.AccountHashedId,
            PageNumber = changeHistory?.PageNumber > 0 ? changeHistory.PageNumber : pageNumber,
            PageSize = pageSize,
            TotalCount = changeHistory?.TotalNumberOfRecords ?? 0,
            TotalNumberOfHistoryRecordsFound = changeHistory?.TotalNumberOfRecords ?? 0,
            TotalChangeHistory = changeHistory?.TotalChangeHistory ?? 0,
            SearchTerm = source.SearchTerm,
            SortField = source.SortField,
            ReverseSort = source.ReverseSort,
            SelectedProvider = source.SelectedProvider,
            SelectedDecision = source.SelectedDecision,
            ProviderFilters = changeHistory?.ChangeHistoryFiltersValue?.ProviderNames ?? new List<string>(),
            DecisionFilters = decisionFilters
        };

        return new GetAllChangeHistoryListViewModel
        {
            AccountHashedId = source.AccountHashedId,
            ChangeHistory = allChanges.Select(c => new GetAllChangeHistoryViewModel
            {
                Id = c.Id,
                LearnerName = c.LearnerName,
                ProviderName = c.ProviderName,
                AppliedDate = c.AppliedDate,
                Description = c.Description,
                ChangeType = (LearningChangeType)c.ChangeType
            }).ToList(),
            AvailableFrom = changeHistory?.AvailableFrom,
            FilterModel = filterModel
        };
    }
}