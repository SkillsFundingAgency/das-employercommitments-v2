using FluentAssertions;
using SFA.DAS.EmployerCommitmentsV2.Contracts;
using SFA.DAS.EmployerCommitmentsV2.Enums;
using SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Responses;
using SFA.DAS.EmployerCommitmentsV2.Web.Mappers.Apprentice;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;
using SFA.DAS.Encoding;
using GetChangeHistoryForEmployerApiRequest = SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Requests.GetAllChangeHistoryRequest;

namespace SFA.DAS.EmployerCommitmentsV2.Web.UnitTests.Mappers.Apprentice;

public class GetAllChangeHistoryRequestToViewModelMapperTests
{
    private const long DecodedAccountId = 12345;

    private Fixture _fixture;
    private GetAllChangeHistoryRequest _request;
    private GetAllChangeHistoryResponse _response;
    private Mock<IApprovalsApiClient> _mockApprovalsApiClient;
    private Mock<IEncodingService> _mockEncodingService;
    private GetAllChangeHistoryRequestToViewModelMapper _mapper;
    private GetChangeHistoryForEmployerApiRequest _capturedApiRequest;

    [SetUp]
    public void Arrange()
    {
        _fixture = new Fixture();

        _request = _fixture.Build<GetAllChangeHistoryRequest>()
            .With(x => x.PageNumber, 1)
            .With(x => x.PageSize, Constants.ChangeHistory.NumberOfChangesPerPage)
            .Create();

        _response = _fixture.Build<GetAllChangeHistoryResponse>()
            .With(x => x.ChangeHistory, _fixture.CreateMany<GetChangeHistoryItem>(50).ToList())
            .With(x => x.TotalNumberOfRecords, 120)
            .With(x => x.TotalChangeHistory, 200)
            .With(x => x.PageNumber, 1)
            .With(x => x.ChangeHistoryFiltersValue, new ChangeHistoryFiltersValue
            {
                Providers =
                [
                    new ChangeHistoryProvider { Ukprn = 10000002, Name = "Provider 1" },
                    new ChangeHistoryProvider { Ukprn = 10000001, Name = "Provider 2" }
                ]
            })
            .Create();

        _mockEncodingService = new Mock<IEncodingService>();
        _mockEncodingService
            .Setup(x => x.Decode(_request.AccountHashedId, EncodingType.AccountId))
            .Returns(DecodedAccountId);

        _mockApprovalsApiClient = new Mock<IApprovalsApiClient>();
        _mockApprovalsApiClient
            .Setup(c => c.GetChangeHistoryForEmployer(It.IsAny<GetChangeHistoryForEmployerApiRequest>(), It.IsAny<CancellationToken>()))
            .Callback<GetChangeHistoryForEmployerApiRequest, CancellationToken>((r, _) => _capturedApiRequest = r)
            .ReturnsAsync(() => _response);

        _mapper = new GetAllChangeHistoryRequestToViewModelMapper(_mockApprovalsApiClient.Object, _mockEncodingService.Object);
    }

    [Test]
    public async Task Then_ApiIsCalledWithRequestValues()
    {
        await _mapper.Map(_request);

        _capturedApiRequest.AccountId.Should().Be(DecodedAccountId);
        _capturedApiRequest.PageNumber.Should().Be(_request.PageNumber);
        _capturedApiRequest.PageItemCount.Should().Be(Constants.ChangeHistory.NumberOfChangesPerPage);
        _capturedApiRequest.SortField.Should().Be(_request.SortField);
        _capturedApiRequest.ReverseSort.Should().Be(_request.ReverseSort);
        _capturedApiRequest.SearchTerm.Should().Be(_request.SearchTerm);
        _capturedApiRequest.SelectedProviderUkprn.Should().Be(_request.SelectedProviderUkprn);
        _capturedApiRequest.SelectedDecision.Should().Be(_request.SelectedDecision);
    }

    [Test]
    public async Task Then_PageNumberLessThanOneIsRequestedAsFirstPage()
    {
        _request.PageNumber = 0;
        _response.PageNumber = 0;

        var viewModel = await _mapper.Map(_request);

        _capturedApiRequest.PageNumber.Should().Be(1);
        viewModel.FilterModel.PageNumber.Should().Be(1);
    }

    [Test]
    public async Task Then_ReturnedChangesAreMapped()
    {
        var viewModel = await _mapper.Map(_request);

        viewModel.ChangeHistory.Select(x => x.Id).Should().Equal(_response.ChangeHistory.Select(x => x.Id));
    }

    [Test]
    public async Task Then_TotalCountIsTotalNumberOfRecords()
    {
        var viewModel = await _mapper.Map(_request);

        viewModel.FilterModel.TotalCount.Should().Be(120);
        viewModel.FilterModel.PageSize.Should().Be(Constants.ChangeHistory.NumberOfChangesPerPage);
        viewModel.FilterModel.TotalPages.Should().Be(3);
    }

    [Test]
    public async Task Then_PageNumberIsTakenFromResponse()
    {
        _request.PageNumber = 2;
        _response.PageNumber = 2;

        var viewModel = await _mapper.Map(_request);

        viewModel.FilterModel.PageNumber.Should().Be(2);
    }

    [Test]
    public async Task Then_FilterValuesAreMapped()
    {
        var viewModel = await _mapper.Map(_request);

        viewModel.AccountHashedId.Should().Be(_request.AccountHashedId);
        viewModel.FilterModel.SearchTerm.Should().Be(_request.SearchTerm);
        viewModel.FilterModel.SelectedProviderUkprn.Should().Be(_request.SelectedProviderUkprn);
        viewModel.FilterModel.SelectedDecision.Should().Be(_request.SelectedDecision);
        viewModel.FilterModel.SortField.Should().Be(_request.SortField);
        viewModel.FilterModel.ReverseSort.Should().Be(_request.ReverseSort);
        viewModel.FilterModel.ProviderFilters.Select(p => p.Name).Should().Equal("Provider 1", "Provider 2");
        viewModel.FilterModel.ProviderFilters.Select(p => p.Ukprn).Should().Equal(10000002, 10000001);
        viewModel.FilterModel.DecisionFilters.Should().Equal(
            LearningChangeType.AutoApproved,
            LearningChangeType.Rejected,
            LearningChangeType.EmployerApproved,
            LearningChangeType.EmployerRejected,
            LearningChangeType.ManualUpdate,
            LearningChangeType.AutoRejected);
    }

    [Test]
    public async Task Then_NullChangeHistoryReturnsEmptyViewModel()
    {
        _response.ChangeHistory = null;
        _response.TotalNumberOfRecords = 0;

        var viewModel = await _mapper.Map(_request);

        viewModel.ChangeHistory.Should().BeEmpty();
        viewModel.FilterModel.TotalCount.Should().Be(0);
    }

    [Test]
    public async Task Then_NullResponseReturnsEmptyViewModel()
    {
        _response = null;

        var viewModel = await _mapper.Map(_request);

        viewModel.ChangeHistory.Should().BeEmpty();
        viewModel.FilterModel.TotalCount.Should().Be(0);
        viewModel.FilterModel.PageNumber.Should().Be(1);
    }

    [Test]
    public async Task Then_AvailableFromIsTakenFromResponse()
    {
        var availableFrom = new DateTime(2024, 3, 15, 10, 22, 0);
        _response.AvailableFrom = availableFrom;

        var viewModel = await _mapper.Map(_request);

        viewModel.AvailableFrom.Should().Be(availableFrom);
        viewModel.ShowAvailableFrom.Should().BeTrue();
    }

    [Test]
    public async Task Then_AvailableFromIsNotCalculatedFromChangeHistory()
    {
        _response.AvailableFrom = null;

        var viewModel = await _mapper.Map(_request);

        viewModel.AvailableFrom.Should().BeNull();
        viewModel.ShowAvailableFrom.Should().BeFalse();
    }

    [Test]
    public async Task Then_TotalChangeHistoryIsMapped()
    {
        var viewModel = await _mapper.Map(_request);

        viewModel.FilterModel.TotalChangeHistory.Should().Be(200);
    }

    [Test]
    public async Task Then_PageNumberMovedBackByApiIsUsed()
    {
        _request.PageNumber = 9;
        _response.PageNumber = 3;

        var viewModel = await _mapper.Map(_request);

        _capturedApiRequest.PageNumber.Should().Be(9);
        viewModel.FilterModel.PageNumber.Should().Be(3);
        viewModel.FilterModel.PageLinks.Single(l => l.IsCurrent == true).Label.Should().Be("3");
    }

    [Test]
    public async Task Then_SearchTermIsTrimmedBeforeSending()
    {
        _request.SearchTerm = "  smith  ";

        await _mapper.Map(_request);

        _capturedApiRequest.SearchTerm.Should().Be("smith");
    }

    [Test]
    public async Task Then_RequestedPageSizeIsSent()
    {
        _request.PageSize = 25;

        var viewModel = await _mapper.Map(_request);

        _capturedApiRequest.PageItemCount.Should().Be(25);
        viewModel.FilterModel.PageSize.Should().Be(25);
    }

    [Test]
    public async Task Then_EmptyProviderNamesGivesEmptyDropdown()
    {
        _response.ChangeHistoryFiltersValue = new ChangeHistoryFiltersValue();

        var viewModel = await _mapper.Map(_request);

        viewModel.FilterModel.ProviderFilters.Should().BeEmpty();
    }

    [Test]
    public async Task Then_NullFiltersValueGivesEmptyDropdown()
    {
        _response.ChangeHistoryFiltersValue = null;

        var viewModel = await _mapper.Map(_request);

        viewModel.FilterModel.ProviderFilters.Should().BeEmpty();
    }

    [Test]
    public async Task Then_NoHistoryForAccountSetsNoChangeHistoryState()
    {
        _response.ChangeHistory = [];
        _response.TotalChangeHistory = 0;
        _response.TotalNumberOfRecords = 0;

        var viewModel = await _mapper.Map(_request);

        viewModel.FilterModel.HasNoChangeHistory.Should().BeTrue();
        viewModel.FilterModel.HasNoFilteredResults.Should().BeFalse();
    }

    [Test]
    public async Task Then_NoFilteredResultsSetsNoFilteredResultsState()
    {
        _response.ChangeHistory = [];
        _response.TotalChangeHistory = 10;
        _response.TotalNumberOfRecords = 0;

        var viewModel = await _mapper.Map(_request);

        viewModel.FilterModel.HasNoChangeHistory.Should().BeFalse();
        viewModel.FilterModel.HasNoFilteredResults.Should().BeTrue();
    }
}
