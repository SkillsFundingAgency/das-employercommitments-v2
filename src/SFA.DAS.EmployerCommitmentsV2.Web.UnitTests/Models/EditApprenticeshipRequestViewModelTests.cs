using FluentAssertions;
using SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Responses;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;

namespace SFA.DAS.EmployerCommitmentsV2.Web.UnitTests.Models;

[TestFixture]
public class EditApprenticeshipRequestViewModelTests
{
    private EditApprenticeshipRequestViewModel _viewModel;

    [SetUp]
    public void Setup()
    {
        _viewModel = new EditApprenticeshipRequestViewModel();
    }

    [Test]
    public void LockedManualFieldsAndFeatures_WhenNotSet_IsNull()
    {
        _viewModel.LockedManualFieldsAndFeatures.Should().BeNull();
    }

    [Test]
    public void LockedManualFieldsAndFeatures_WhenSet_ReturnsSameList()
    {
        var lockedFields = new List<ManualFieldOrFeature> { ManualFieldOrFeature.StartDate };

        _viewModel.LockedManualFieldsAndFeatures = lockedFields;

        _viewModel.LockedManualFieldsAndFeatures.Should().BeSameAs(lockedFields);
    }

    [Test]
    public void IsStartDateManualEditLockedForUpdate_WhenNoLocksSet_IsFalse()
    {
        _viewModel.IsStartDateManualEditLockedForUpdate.Should().BeFalse();
    }

    [Test]
    public void IsStartDateManualEditLockedForUpdate_WhenIsLockedForUpdate_IsTrue()
    {
        _viewModel.IsLockedForUpdate = true;

        _viewModel.IsStartDateManualEditLockedForUpdate.Should().BeTrue();
    }

    [Test]
    public void IsStartDateManualEditLockedForUpdate_WhenIsUpdateLockedForStartDateAndCourse_IsTrue()
    {
        _viewModel.IsUpdateLockedForStartDateAndCourse = true;

        _viewModel.IsStartDateManualEditLockedForUpdate.Should().BeTrue();
    }

    [Test]
    public void IsStartDateManualEditLockedForUpdate_WhenStartDateIsLockedField_IsTrue()
    {
        _viewModel.LockedManualFieldsAndFeatures = new List<ManualFieldOrFeature> { ManualFieldOrFeature.StartDate };

        _viewModel.IsStartDateManualEditLockedForUpdate.Should().BeTrue();
    }

    [Test]
    public void IsStartDateManualEditLockedForUpdate_WhenOnlyOtherFieldsAreLocked_IsFalse()
    {
        _viewModel.LockedManualFieldsAndFeatures = new List<ManualFieldOrFeature> { ManualFieldOrFeature.EndDate, ManualFieldOrFeature.Cost };

        _viewModel.IsStartDateManualEditLockedForUpdate.Should().BeFalse();
    }

    [Test]
    public void IsEndDateManualEditLockedForUpdate_WhenNoLocksSet_IsFalse()
    {
        _viewModel.IsEndDateManualEditLockedForUpdate.Should().BeFalse();
    }

    [Test]
    public void IsEndDateManualEditLockedForUpdate_WhenEndDateIsLockedField_IsTrue()
    {
        _viewModel.LockedManualFieldsAndFeatures = new List<ManualFieldOrFeature> { ManualFieldOrFeature.EndDate };

        _viewModel.IsEndDateManualEditLockedForUpdate.Should().BeTrue();
    }

    [Test]
    public void IsEndDateManualEditLockedForUpdate_WhenOnlyOtherFieldsAreLocked_IsFalse()
    {
        _viewModel.LockedManualFieldsAndFeatures = new List<ManualFieldOrFeature> { ManualFieldOrFeature.StartDate, ManualFieldOrFeature.Cost };

        _viewModel.IsEndDateManualEditLockedForUpdate.Should().BeFalse();
    }

    [Test]
    public void IsCostManualEditLockedForUpdate_WhenNoLocksSet_IsFalse()
    {
        _viewModel.IsCostManualEditLockedForUpdate.Should().BeFalse();
    }

    [Test]
    public void IsCostManualEditLockedForUpdate_WhenIsLockedForUpdate_IsTrue()
    {
        _viewModel.IsLockedForUpdate = true;

        _viewModel.IsCostManualEditLockedForUpdate.Should().BeTrue();
    }

    [Test]
    public void IsCostManualEditLockedForUpdate_WhenCostIsLockedField_IsTrue()
    {
        _viewModel.LockedManualFieldsAndFeatures = new List<ManualFieldOrFeature> { ManualFieldOrFeature.Cost };

        _viewModel.IsCostManualEditLockedForUpdate.Should().BeTrue();
    }

    [Test]
    public void IsCostManualEditLockedForUpdate_WhenOnlyOtherFieldsAreLocked_IsFalse()
    {
        _viewModel.LockedManualFieldsAndFeatures = new List<ManualFieldOrFeature> { ManualFieldOrFeature.StartDate, ManualFieldOrFeature.EndDate };

        _viewModel.IsCostManualEditLockedForUpdate.Should().BeFalse();
    }
}