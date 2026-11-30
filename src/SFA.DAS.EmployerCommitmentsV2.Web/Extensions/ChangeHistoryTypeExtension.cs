using SFA.DAS.EmployerCommitmentsV2.Enums;

namespace SFA.DAS.EmployerCommitmentsV2.Web.Extensions;

public static class ChangeHistoryTypeExtension
{
    public static string GetFilterLabel(this LearningChangeType changeType)
    {
        return changeType switch
        {
            LearningChangeType.AutoApproved => "Auto approved",
            LearningChangeType.Rejected => "Rejected",
            LearningChangeType.EmployerApproved => "Employer approved",
            LearningChangeType.EmployerRejected => "Employer rejected",
            LearningChangeType.ManualUpdate => "Manual update",
            LearningChangeType.AutoRejected => "Auto rejected",
            _ => changeType.ToString(),
        };
    }

    public static string GetDisplayClass(this LearningChangeType changeType)
    {
        return changeType switch
        {
            LearningChangeType.AutoApproved => "govuk-tag--grey",
            LearningChangeType.Rejected or LearningChangeType.EmployerRejected or LearningChangeType.AutoRejected => "govuk-tag--red",
            LearningChangeType.EmployerApproved or LearningChangeType.ManualUpdate => "govuk-tag--green",
            _ => string.Empty,
        };
    }
}