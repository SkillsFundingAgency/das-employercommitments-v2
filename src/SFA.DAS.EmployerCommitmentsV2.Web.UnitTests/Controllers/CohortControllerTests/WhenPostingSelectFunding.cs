using FluentAssertions;
using SFA.DAS.CommitmentsV2.Api.Client;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.EmployerCommitmentsV2.Contracts;
using SFA.DAS.EmployerCommitmentsV2.Interfaces;
using SFA.DAS.EmployerCommitmentsV2.Web.Controllers;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Cohort;
using SFA.DAS.Employer.Shared.UI;
using SFA.DAS.Encoding;

namespace SFA.DAS.EmployerCommitmentsV2.Web.UnitTests.Controllers.CohortControllerTests;

[TestFixture]
public class WhenPostingSelectFunding
{
    private CohortController _controller;
    private SelectFundingViewModel _model;
    private AddApprenticeshipCacheModel _cacheModel;
    private Mock<ICacheStorageService> _cacheStorageService;
    private UrlBuilder _urlBuilder;

    [SetUp]
    public void Arrange()
    {
        var autoFixture = new Fixture();
        _model = autoFixture.Create<SelectFundingViewModel>();

        _cacheModel = autoFixture.Create<AddApprenticeshipCacheModel>();
        _model.ApprenticeshipSessionKey = Guid.Parse("9a3f634c-72f1-4f64-971c-3debc9618956");
        _cacheModel.ApprenticeshipSessionKey = _model.ApprenticeshipSessionKey.Value;
        _cacheModel.AccountHashedId = "ACCHASHID123";
        _cacheModel.AccountLegalEntityHashedId = "ACCLEAGALHASHID123";

        _cacheStorageService = new Mock<ICacheStorageService>();
        _cacheStorageService.Setup(x => x.RetrieveFromCache<AddApprenticeshipCacheModel>(_cacheModel.ApprenticeshipSessionKey))
           .ReturnsAsync(_cacheModel);

        _urlBuilder = new UrlBuilder("test");

        _controller = new CohortController(Mock.Of<ICommitmentsApiClient>(),
            Mock.Of<ILogger<CohortController>>(),
            _urlBuilder,
            Mock.Of<IModelMapper>(),
            Mock.Of<IEncodingService>(),
            Mock.Of<IApprovalsApiClient>(),
            _cacheStorageService.Object);
    }
      
    [TearDown]
    public void TearDown() => _controller?.Dispose();

    [Test]
    public async Task And_SelectedFunding_Is_Levy_Approved_Transfer_Then_Redirect_To_LTMTransfersConnection()
    {
        _model.FundingType = FundingType.LtmTransfers;

        var result = await _controller.SelectFundingType(_model);

        var redirectToActionResult = result as RedirectToActionResult;
        redirectToActionResult.ActionName.Should().Be("SelectAcceptedLevyTransferConnection");
        redirectToActionResult.RouteValues["AccountHashedId"].Should().Be(_cacheModel.AccountHashedId);
        redirectToActionResult.RouteValues["ApprenticeshipSessionKey"].Should().Be(_cacheModel.ApprenticeshipSessionKey);
    }

    [Test]
    public async Task And_SelectedFunding_Is_Direct_Transfer_Then_Redirect_To_SelectDirectTransferConnection()
    {
        _model.FundingType = FundingType.DirectTransfers;

        var result = await _controller.SelectFundingType(_model);

        var redirectToActionResult = result as RedirectToActionResult;
        redirectToActionResult.ActionName.Should().Be("SelectDirectTransferConnection");
        redirectToActionResult.RouteValues["AccountHashedId"].Should().Be(_cacheModel.AccountHashedId);
        redirectToActionResult.RouteValues["ApprenticeshipSessionKey"].Should().Be(_cacheModel.ApprenticeshipSessionKey);
    }

    [Test]
    public async Task And_SelectedFunding_Is_UnallocatedReservations_Then_Redirect_To_Reservation()
    {
        _model.FundingType = FundingType.UnallocatedReservations;

        var result = await _controller.SelectFundingType(_model);

        var redirectResult = result as RedirectResult;
        redirectResult.Url.Should().Be("https://securefunding.test-eas.apprenticeships.education.gov.uk/accounts/ACCHASHID123/reservations/ACCLEAGALHASHID123/select?beforeProviderSelected=true&apprenticeshipSessionKey=9a3f634c-72f1-4f64-971c-3debc9618956");
    }

    [TestCase(FundingType.CurrentLevy)]
    [TestCase(FundingType.AdditionalReservations)]
    public async Task And_SelectedFunding_Is_AnotherType(FundingType fundingType)
    {
        _model.FundingType = fundingType;

        var result = await _controller.SelectFundingType(_model);

        var redirectToActionResult = result as RedirectToActionResult;
        redirectToActionResult.ActionName.Should().Be("SelectProvider");
        redirectToActionResult.RouteValues["AccountHashedId"].Should().Be(_cacheModel.AccountHashedId);
        redirectToActionResult.RouteValues["ApprenticeshipSessionKey"].Should().Be(_cacheModel.ApprenticeshipSessionKey);
    }
}