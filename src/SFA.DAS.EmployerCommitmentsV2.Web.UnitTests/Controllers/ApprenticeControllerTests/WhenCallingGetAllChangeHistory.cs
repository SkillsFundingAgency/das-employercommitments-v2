using FluentAssertions;
using SFA.DAS.EmployerCommitmentsV2.Web.Cookies;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;

namespace SFA.DAS.EmployerCommitmentsV2.Web.UnitTests.Controllers.ApprenticeControllerTests;

public class WhenCallingGetAllChangeHistory
{
    private WhenGettingAllChangeHistoryFixture _fixture;

    [SetUp]
    public void Arrange() => _fixture = new WhenGettingAllChangeHistoryFixture();

    [Test]
    public async Task ThenVerifyMapperWasCalled()
    {
        await _fixture.GetAllChangeHistory();

        _fixture.VerifyMapperWasCalled();
    }

    [Test]
    public async Task ThenReturnsViewModel()
    {
        var result = await _fixture.GetAllChangeHistory();

        _fixture.VerifyViewModel(result as ViewResult);
    }

    [Test]
    public async Task AndNotFromSearch_ThenRequestIsSavedToCookie()
    {
        _fixture.WithFromSearch(false);

        await _fixture.GetAllChangeHistory();

        _fixture.VerifyCookieUpdatedWithRequest();
    }

    [Test]
    public async Task AndFromSearchWithSavedRequest_ThenSavedRequestIsMapped()
    {
        _fixture.WithFromSearch(true).WithSavedRequest();

        await _fixture.GetAllChangeHistory();

        _fixture.VerifyMapperCalledWithSavedRequest();
        _fixture.VerifyCookieNotUpdated();
    }

    [Test]
    public async Task AndFromSearchWithNoSavedRequest_ThenIncomingRequestIsMappedAndSaved()
    {
        _fixture.WithFromSearch(true);

        await _fixture.GetAllChangeHistory();

        _fixture.VerifyMapperWasCalled();
        _fixture.VerifyCookieUpdatedWithRequest();
    }
}

public class WhenGettingAllChangeHistoryFixture : ApprenticeControllerTestFixtureBase
{
    private readonly GetAllChangeHistoryRequest _request;
    private readonly GetAllChangeHistoryListViewModel _viewModel;
    private GetAllChangeHistoryRequest _savedRequest;

    public WhenGettingAllChangeHistoryFixture()
    {
        var fixture = new Fixture();

        _request = fixture.Create<GetAllChangeHistoryRequest>();
        _viewModel = fixture.Create<GetAllChangeHistoryListViewModel>();

        MockMapper.Setup(m => m.Map<GetAllChangeHistoryListViewModel>(It.IsAny<GetAllChangeHistoryRequest>())).ReturnsAsync(_viewModel);
    }

    public WhenGettingAllChangeHistoryFixture WithFromSearch(bool fromSearch)
    {
        _request.FromSearch = fromSearch;
        return this;
    }

    public WhenGettingAllChangeHistoryFixture WithSavedRequest()
    {
        _savedRequest = new Fixture().Create<GetAllChangeHistoryRequest>();
        MockChangeHistoryCookieStorage.Setup(c => c.Get(CookieNames.GetAllChangeHistory)).Returns(_savedRequest);
        return this;
    }

    public void VerifyCookieUpdatedWithRequest() =>
        MockChangeHistoryCookieStorage.Verify(c => c.Update(CookieNames.GetAllChangeHistory, _request, It.IsAny<int>()), Times.Once);

    public void VerifyCookieNotUpdated() =>
        MockChangeHistoryCookieStorage.Verify(c => c.Update(It.IsAny<string>(), It.IsAny<GetAllChangeHistoryRequest>(), It.IsAny<int>()), Times.Never);

    public void VerifyMapperCalledWithSavedRequest() =>
        MockMapper.Verify(m => m.Map<GetAllChangeHistoryListViewModel>(_savedRequest));

    public async Task<IActionResult> GetAllChangeHistory()
    {
        var result = await Controller.GetAllChangeHistory(_request);

        return result as ViewResult;
    }

    public void VerifyMapperWasCalled()
    {
        MockMapper.Verify(m => m.Map<GetAllChangeHistoryListViewModel>(_request));
    }

    public void VerifyViewModel(ViewResult viewResult)
    {
        var viewModel = viewResult.Model as GetAllChangeHistoryListViewModel;

        viewModel.Should().Be(_viewModel);
    }
}