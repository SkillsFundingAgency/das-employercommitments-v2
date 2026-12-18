using AutoFixture.Kernel;
using FluentAssertions;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.Employer.Shared.UI;
using SFA.DAS.EmployerCommitmentsV2.Interfaces;
using SFA.DAS.EmployerCommitmentsV2.Web.Controllers;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Cohort;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.EmployerCommitmentsV2.Web.UnitTests.Controllers.CohortControllerTests;

[TestFixture]
public class WhenGettingSelectFundingOptions
{
    [Test, MoqAutoData]
    public async Task ThenMapsTheRequestToViewModel(
        SelectFundingViewModel viewModel,
        AddApprenticeshipCacheModel cacheModel,
        [Frozen] Mock<ICacheStorageService> cacheStorageService,
        [Frozen] Mock<IModelMapper> mockMapper,
        [Greedy] CohortController controller)
    {
        cacheModel.EncodedPledgeApplicationId = null;
        cacheModel.TransferSenderId = null;

        viewModel.IsLevyAccount = false;
        viewModel.HasDirectTransfersAvailable = true;

        cacheStorageService
            .Setup(x => x.RetrieveFromCache<AddApprenticeshipCacheModel>(cacheModel.ApprenticeshipSessionKey))
            .ReturnsAsync(cacheModel);

        mockMapper
            .Setup(mapper => mapper.Map<SelectFundingViewModel>(cacheModel))
            .ReturnsAsync(viewModel);

        await controller.SelectFunding(cacheModel.ApprenticeshipSessionKey);

        mockMapper.Verify(x => x.Map<SelectFundingViewModel>(cacheModel), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task ThenReturnsView(
        AddApprenticeshipCacheModel cacheModel,
        [Frozen] Mock<ICacheStorageService> cacheStorageService,
        SelectFundingViewModel viewModel,
        [Frozen] Mock<IModelMapper> mockMapper,
        [Greedy] CohortController controller)
    {
        cacheModel.EncodedPledgeApplicationId = null;
        cacheModel.TransferSenderId = null;
        viewModel.IsLevyAccount = false;
        viewModel.HasDirectTransfersAvailable = true;

        cacheStorageService
            .Setup(x => x.RetrieveFromCache<AddApprenticeshipCacheModel>(cacheModel.ApprenticeshipSessionKey))
            .ReturnsAsync(cacheModel);

        mockMapper
            .Setup(mapper => mapper.Map<SelectFundingViewModel>(cacheModel))
            .ReturnsAsync(viewModel);

        var result = await controller.SelectFunding(cacheModel.ApprenticeshipSessionKey) as ViewResult;

        result.ViewName.Should().BeNull();
        result.Model.Should().Be(viewModel);
    }

    [Test, MoqAutoData]
    public async Task AndEncodedPledgeIsSetThenRedirectsToSelectProvider(
        AddApprenticeshipCacheModel cacheModel,
        [Frozen] Mock<ICacheStorageService> cacheStorageService,
        [Greedy] CohortController controller)
    {
        cacheModel.EncodedPledgeApplicationId = "XXXXXXX";
        cacheModel.TransferSenderId = null;

        cacheStorageService
            .Setup(x => x.RetrieveFromCache<AddApprenticeshipCacheModel>(cacheModel.ApprenticeshipSessionKey))
            .ReturnsAsync(cacheModel);

        var result = await controller.SelectFunding(cacheModel.ApprenticeshipSessionKey) as RedirectToActionResult;

        result.ActionName.Should().Be("SelectProvider");
        result.RouteValues["AccountHashedId"].Should().Be(cacheModel.AccountHashedId);
        result.RouteValues["ApprenticeshipSessionKey"].Should().Be(cacheModel.ApprenticeshipSessionKey);
    }
    
    [Test, MoqAutoData]
    public async Task AndTransferSenderIdIsSetThenRedirectsToSelectProvider(
        AddApprenticeshipCacheModel cacheModel,
        [Frozen] Mock<ICacheStorageService> cacheStorageService,
        [Greedy] CohortController controller)
    {
        cacheModel.EncodedPledgeApplicationId = null;
        cacheModel.TransferSenderId = "XXXXX";

        cacheStorageService
            .Setup(x => x.RetrieveFromCache<AddApprenticeshipCacheModel>(cacheModel.ApprenticeshipSessionKey))
            .ReturnsAsync(cacheModel);

        var result = await controller.SelectFunding(cacheModel.ApprenticeshipSessionKey) as RedirectToActionResult;

        result.ActionName.Should().Be("SelectProvider");
        result.RouteValues["AccountHashedId"].Should().Be(cacheModel.AccountHashedId);
        result.RouteValues["ApprenticeshipSessionKey"].Should().Be(cacheModel.ApprenticeshipSessionKey);
    }

    [Test, MoqAutoData]
    public async Task AndIsLevyWithOnlyLevyFundsAvailableThenRedirectsToSelectProvider(
        AddApprenticeshipCacheModel cacheModel,
        [Frozen] Mock<ICacheStorageService> cacheStorageService,
        SelectFundingViewModel viewModel,
        [Frozen] Mock<IModelMapper> mockMapper,
        [Greedy] CohortController controller)
    {
        cacheModel.EncodedPledgeApplicationId = null;
        cacheModel.TransferSenderId = null;
        viewModel.IsLevyAccount = true;
        viewModel.HasDirectTransfersAvailable = false;
        viewModel.HasLtmTransfersAvailable = false;
        // reservation funds will return as available always for a LEVY account.

        cacheStorageService
            .Setup(x => x.RetrieveFromCache<AddApprenticeshipCacheModel>(cacheModel.ApprenticeshipSessionKey))
            .ReturnsAsync(cacheModel);

        mockMapper.Setup(mapper => mapper.Map<SelectFundingViewModel>(cacheModel)).ReturnsAsync(viewModel);

        var result = await controller.SelectFunding(cacheModel.ApprenticeshipSessionKey) as RedirectToActionResult;

        result.ActionName.Should().Be("SelectProvider");
        result.RouteValues["AccountHashedId"].Should().Be(cacheModel.AccountHashedId);
        result.RouteValues["ApprenticeshipSessionKey"].Should().Be(cacheModel.ApprenticeshipSessionKey);
    }
    
    [Test, MoqAutoData]
    public async Task AndIsNonLevyWithOnlyCreateNewReservationFundsAvailableThenRedirectsToSelectProvider(
        IFixture fixture,
        AddApprenticeshipCacheModel cacheModel,
        [Frozen] Mock<ICacheStorageService> cacheStorageService,
        SelectFundingViewModel viewModel,
        [Frozen] Mock<IModelMapper> mockMapper)
    {
        // Arrange
        fixture.Inject(new UrlBuilder("test"));
        fixture.Customize(new ConstructorCustomization(typeof(CohortController), new GreedyConstructorQuery()));
        var controller = fixture.Create<CohortController>();
        cacheModel.EncodedPledgeApplicationId = null;
        cacheModel.TransferSenderId = null;
        cacheModel.AccountHashedId = "ACCHASHID123";
        cacheModel.AccountLegalEntityHashedId = "ACCLEAGALHASHID123";
        cacheModel.ApprenticeshipSessionKey = Guid.Parse("9a3f634c-72f1-4f64-971c-3debc9618956");
        viewModel.IsLevyAccount = false;
        viewModel.HasDirectTransfersAvailable = false;
        viewModel.HasLtmTransfersAvailable = false;
        viewModel.HasUnallocatedReservationsAvailable = false;

        cacheStorageService
            .Setup(x => x.RetrieveFromCache<AddApprenticeshipCacheModel>(cacheModel.ApprenticeshipSessionKey))
            .ReturnsAsync(cacheModel);

        mockMapper.Setup(mapper => mapper.Map<SelectFundingViewModel>(cacheModel)).ReturnsAsync(viewModel);

        // Act
        var result = await controller.SelectFunding(cacheModel.ApprenticeshipSessionKey) as RedirectResult;

        // Assert
        result.Url.Should().Be("https://securefunding.test-eas.apprenticeships.education.gov.uk/accounts/ACCHASHID123/reservations/ACCLEAGALHASHID123/select?beforeProviderSelected=true&apprenticeshipSessionKey=9a3f634c-72f1-4f64-971c-3debc9618956");
    }
}