using FluentAssertions;
using SFA.DAS.EmployerCommitmentsV2.Enums;
using SFA.DAS.EmployerCommitmentsV2.Web.Extensions;

namespace SFA.DAS.EmployerCommitmentsV2.Web.UnitTests.Extensions;

public class WhenGettingLearningChangeTypeFilterLabel
{
    [TestCase(LearningChangeType.AutoApproved, "Auto approved")]
    [TestCase(LearningChangeType.EmployerApproved, "Approved")]
    [TestCase(LearningChangeType.EmployerRejected, "Declined")]
    [TestCase(LearningChangeType.ManualUpdate, "Manual update")]
    [TestCase(LearningChangeType.AutoRejected, "Auto rejected")]
    public void ThenReadableLabelIsReturned(LearningChangeType type, string expected)
    {
        type.GetFilterLabel().Should().Be(expected);
    }

    [TestCase(LearningChangeType.AutoApproved, 0)]
    [TestCase(LearningChangeType.EmployerApproved, 2)]
    [TestCase(LearningChangeType.EmployerRejected, 3)]
    [TestCase(LearningChangeType.ManualUpdate, 4)]
    [TestCase(LearningChangeType.AutoRejected, 5)]
    public void ThenEnumValuesMatchApiContract(LearningChangeType type, int expected)
    {
        ((int)type).Should().Be(expected);
    }
}