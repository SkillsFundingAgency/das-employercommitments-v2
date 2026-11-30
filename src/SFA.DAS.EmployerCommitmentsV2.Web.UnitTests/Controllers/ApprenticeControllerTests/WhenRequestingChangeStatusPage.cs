using FluentAssertions;
using SFA.DAS.CommitmentsV2.Api.Client;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.CommitmentsV2.Types;
using DomainType = SFA.DAS.Common.Domain.Types;
using SFA.DAS.EmployerCommitmentsV2.Contracts;
using SFA.DAS.EmployerCommitmentsV2.Interfaces;
using SFA.DAS.EmployerCommitmentsV2.Web.Controllers;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;

namespace SFA.DAS.EmployerCommitmentsV2.Web.UnitTests.Controllers.ApprenticeControllerTests;

public class WhenRequestingChangeStatusPage : ApprenticeControllerTestBase
{
    [SetUp]
    public void Arrange()
    {
        MockModelMapper = new Mock<IModelMapper>();
        MockCookieStorageService = new Mock<Interfaces.ICookieStorageService<IndexRequest>>();
        MockCommitmentsApiClient = new Mock<ICommitmentsApiClient>();
        CacheStorageService = new Mock<ICacheStorageService>();
        ApprovalsApiClient = new Mock<IApprovalsApiClient>();

        Controller = new ApprenticeController(MockModelMapper.Object,
            MockCookieStorageService.Object,
            Mock.Of<Interfaces.ICookieStorageService<GetAllChangeHistoryRequest>>(),
            MockCommitmentsApiClient.Object,
            CacheStorageService.Object,
            Mock.Of<ILogger<ApprenticeController>>(),
            ApprovalsApiClient.Object);
    }

    [Test]
    public async Task AndCurrentStatusIsLive_Then_ApprenticeshipView_IsReturned_For_Apprenticeship()
    {
        MockModelMapper.Setup(m => m.Map<ChangeStatusRequestViewModel>(It.IsAny<ChangeStatusRequest>()))
            .ReturnsAsync(new ChangeStatusRequestViewModel { CurrentStatus = ApprenticeshipStatus.Live, LearningType = DomainType.LearningType.Apprenticeship });

        var result = await Controller.ChangeStatus(new ChangeStatusRequest());

        var viewResult = result as ViewResult;
        result.Should().BeOfType<ViewResult>();
        viewResult.ViewName.Should().Be("ChangeStatus.Apprenticeship");
    }

    [Test]
    public async Task AndCurrentStatusIsLive_Then_ApprenticeshipView_IsReturned_For_FoundationApprenticeship()
    {
        MockModelMapper.Setup(m => m.Map<ChangeStatusRequestViewModel>(It.IsAny<ChangeStatusRequest>()))
            .ReturnsAsync(new ChangeStatusRequestViewModel { CurrentStatus = ApprenticeshipStatus.Live, LearningType = DomainType.LearningType.FoundationApprenticeship });

        var result = await Controller.ChangeStatus(new ChangeStatusRequest());

        var viewResult = result as ViewResult;
        result.Should().BeOfType<ViewResult>();
        viewResult.ViewName.Should().Be("ChangeStatus.Apprenticeship");
    }

    [Test]
    public async Task AndCurrentStatusIsLive_Then_ApprenticeshipUnitView_IsReturned_For_ApprenticeshipUnit()
    {
        MockModelMapper.Setup(m => m.Map<ChangeStatusRequestViewModel>(It.IsAny<ChangeStatusRequest>()))
            .ReturnsAsync(new ChangeStatusRequestViewModel { CurrentStatus = ApprenticeshipStatus.Live, LearningType = DomainType.LearningType.ApprenticeshipUnit });

        var result = await Controller.ChangeStatus(new ChangeStatusRequest());

        var viewResult = result as ViewResult;
        result.Should().BeOfType<ViewResult>();
        viewResult.ViewName.Should().Be("ChangeStatus.ApprenticeshipUnit");
    }
}