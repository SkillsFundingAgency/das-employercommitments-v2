using FluentAssertions;
using SFA.DAS.CommitmentsV2.Types;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;

namespace SFA.DAS.EmployerCommitmentsV2.Web.UnitTests.Models;

public class ApprenticeshipDetailsRequestViewModelTests
{
    [TestCaseSource(nameof(ActionRequiredBannerCases))]
    public void ThenTheExpectedActionRequiredBannersShouldBeShown(
        PendingChanges pendingChanges,
        bool hasPendingChangeOfProviderRequest,
        Party pendingChangeOfProviderRequestWithParty,
        bool pendingDataLockChange,
        bool pendingDataLockRestart,
        bool pendingOverlappingTrainingDateRequest,
        ActionRequiredBanner expected)
    {
        //Arrange
        var viewModel = new ApprenticeshipDetailsRequestViewModel
        {
            PendingChanges = pendingChanges,
            HasPendingChangeOfProviderRequest = hasPendingChangeOfProviderRequest,
            PendingChangeOfProviderRequestWithParty = pendingChangeOfProviderRequestWithParty,
            PendingDataLockChange = pendingDataLockChange,
            PendingDataLockRestart = pendingDataLockRestart,
            HasPendingOverlappingTrainingDateRequest = pendingOverlappingTrainingDateRequest
        };

        //Act
        var actionBanners = viewModel.GetActionRequiredBanners();

        //Assert
        Assert.That(actionBanners.HasFlag(expected), Is.True);
    }

    [TestCase(0, "")]
    [TestCase(1, "Checking apprentice is a new employee")]
    [TestCase(2, "Checking apprentice is a new employee")]
    [TestCase(3, "Not eligible: not a new employee")]
    [TestCase(4, "Eligible for first payment")]
    [TestCase(5, "Not eligible: not employed")]
    [TestCase(6, "Eligible for second payment")]
    [TestCase(7, "Not eligible for second payment")]
    [TestCase(8, "Could not complete pre-employment checks:")]
    [TestCase(9, "Could not complete employment checks:")]
    [TestCase(10, "Could not complete employment checks:")]
    [TestCase(99, "")]
    public void HiringPaymentStatusDescription_IsMappedFromStatus(int status, string expectedDescription)
    {
        var viewModel = new ApprenticeshipDetailsRequestViewModel { HiringPaymentStatus = status };

        viewModel.HiringPaymentStatusDescription.Should().Be(expectedDescription);
    }

    [TestCase(8, true, "Could not complete pre-employment checks:")]
    [TestCase(9, true, "Could not complete employment checks:")]
    [TestCase(10, true, "Could not complete employment checks:")]
    [TestCase(1, false, "Checking apprentice is a new employee")]
    [TestCase(2, false, "Checking apprentice is a new employee")]
    [TestCase(3, false, "Not eligible: not a new employee")]
    [TestCase(4, false, "Eligible for first payment")]
    [TestCase(5, false, "Not eligible: not employed")]
    [TestCase(6, false, "Eligible for second payment")]
    [TestCase(7, false, "Not eligible for second payment")]
    [TestCase(0, false, "")]
    [TestCase(99, false, "")]
    public void HiringPaymentStatusDisplayText_IsMappedFromStatus(int status, bool expectedLink, string expectedText)
    {
        var viewModel = new ApprenticeshipDetailsRequestViewModel { HiringPaymentStatus = status };

        viewModel.ShowHiringPaymentContactUsLink.Should().Be(expectedLink);
        viewModel.HiringPaymentStatusDescription.Should().Be(expectedText);
    }

    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(3, false)]
    [TestCase(8, true)]
    public void WithdrawnBeforeFirstInstalmentOutcome_ShowsWithdrawnDescription(int status, bool expectedLink)
    {
        var viewModel = new ApprenticeshipDetailsRequestViewModel
        {
            HiringPaymentStatus = status,
            ApprenticeshipStatus = ApprenticeshipStatus.Stopped,
            StopDate = DateTime.UtcNow
        };

        viewModel.HiringPaymentStatusDescription.Should().Be("Not eligible: apprentice withdrawn");
        viewModel.ShowHiringPaymentContactUsLink.Should().Be(expectedLink);
    }

    [TestCase(4, "Eligible for first payment", false)]
    [TestCase(5, "Not eligible: not employed", false)]
    [TestCase(6, "Eligible for second payment", false)]
    [TestCase(7, "Not eligible for second payment", false)]
    [TestCase(9, "Could not complete employment checks:", true)]
    [TestCase(10, "Could not complete employment checks:", true)]
    public void WithdrawnAfterFirstInstalmentOutcome_KeepsExistingDescription(int status, string expectedText, bool expectedLink)
    {
        var viewModel = new ApprenticeshipDetailsRequestViewModel
        {
            HiringPaymentStatus = status,
            ApprenticeshipStatus = ApprenticeshipStatus.Stopped,
            StopDate = DateTime.UtcNow
        };

        viewModel.HiringPaymentStatusDescription.Should().Be(expectedText);
        viewModel.ShowHiringPaymentContactUsLink.Should().Be(expectedLink);
    }

    [Test]
    public void NotWithdrawn_PreInstalmentStatus_KeepsExistingDescription()
    {
        var viewModel = new ApprenticeshipDetailsRequestViewModel
        {
            HiringPaymentStatus = 1,
            ApprenticeshipStatus = ApprenticeshipStatus.Live
        };

        viewModel.HiringPaymentStatusDescription.Should().Be("Checking apprentice is a new employee");
    }

    [Test]
    public void StoppedWithoutStopDate_KeepsPreInstalmentDescription()
    {
        var viewModel = new ApprenticeshipDetailsRequestViewModel
        {
            HiringPaymentStatus = 1,
            ApprenticeshipStatus = ApprenticeshipStatus.Stopped,
            StopDate = null
        };

        viewModel.HiringPaymentStatusDescription.Should().Be("Checking apprentice is a new employee");
    }

    [Test]
    public void WithdrawnWithNullHiringPaymentStatus_HasNoDescription()
    {
        var viewModel = new ApprenticeshipDetailsRequestViewModel
        {
            ApprenticeshipStatus = ApprenticeshipStatus.Stopped,
            StopDate = DateTime.UtcNow
        };

        viewModel.HiringPaymentStatusDescription.Should().BeEmpty();
    }

    [Test]
    public void NullHiringPaymentStatus_HasNoDescriptionOrLink()
    {
        var viewModel = new ApprenticeshipDetailsRequestViewModel();

        viewModel.HiringPaymentStatus.Should().BeNull();
        viewModel.HiringPaymentStatusDescription.Should().BeEmpty();
        viewModel.ShowHiringPaymentContactUsLink.Should().BeFalse();
    }

    private static object[] ActionRequiredBannerCases =
    {
        new object[] { PendingChanges.None, false, Party.None, false, false, false, ActionRequiredBanner.None },
        new object[] { PendingChanges.ReadyForApproval, false, Party.None, false, false, false, ActionRequiredBanner.PendingChangeForApproval },
        new object[] { PendingChanges.None, true, Party.Employer, false, false, false, ActionRequiredBanner.InFlightChangeOfProviderPendingEmployer },
        new object[] { PendingChanges.None, false, Party.None, true, false, false, ActionRequiredBanner.DataLockChange },
        new object[] { PendingChanges.None, false, Party.None, false, true, false, ActionRequiredBanner.DataLockRestart },
        new object[] { PendingChanges.ReadyForApproval, true, Party.Employer, false, false, false, ActionRequiredBanner.PendingChangeForApproval | ActionRequiredBanner.InFlightChangeOfProviderPendingEmployer },
        new object[] { PendingChanges.None, false, Party.None, true, true, false, ActionRequiredBanner.DataLockChange | ActionRequiredBanner.DataLockRestart },
        new object[] { PendingChanges.ReadyForApproval, true, Party.Employer, true, true, false, ActionRequiredBanner.PendingChangeForApproval | ActionRequiredBanner.InFlightChangeOfProviderPendingEmployer | ActionRequiredBanner.DataLockChange | ActionRequiredBanner.DataLockRestart },
        new object[] { PendingChanges.None, false, Party.None, false, false, true, ActionRequiredBanner.PendingOverlappingTrainingDateRequest }
    };

    [TestCaseSource(nameof(ChangeToApprenticeshipBannerCases))]
    public void ThenTheExpectedChangeToApprenticeshipBannersShouldBeShown(
        PendingChanges pendingChanges,
        bool hasPendingChangeOfProviderRequest,
        Party pendingChangeOfProviderRequestWithParty,
        ChangeToApprenticeshipBanner expected)
    {
        //Arrange
        var viewModel = new ApprenticeshipDetailsRequestViewModel
        {
            PendingChanges = pendingChanges,
            HasPendingChangeOfProviderRequest = hasPendingChangeOfProviderRequest,
            PendingChangeOfProviderRequestWithParty = pendingChangeOfProviderRequestWithParty
        };

        //Act
        var changeToApprenticeshipBanners = viewModel.GetChangeToApprenticeshipBanners();

        //Assert
        Assert.That(changeToApprenticeshipBanners.HasFlag(expected), Is.True);
    }

    private static object[] ChangeToApprenticeshipBannerCases =
    {
        new object[] { PendingChanges.None, false, Party.None, ChangeToApprenticeshipBanner.None },
        new object[] { PendingChanges.WaitingForApproval, false, Party.None, ChangeToApprenticeshipBanner.PendingChangeWaitingForApproval },
        new object[] { PendingChanges.None, true, Party.Provider, ChangeToApprenticeshipBanner.InFlightChangeOfProviderPendingOther },
        new object[] { PendingChanges.WaitingForApproval, true, Party.Provider, ChangeToApprenticeshipBanner.PendingChangeWaitingForApproval | ChangeToApprenticeshipBanner.InFlightChangeOfProviderPendingOther }
    };
}