using System.ComponentModel;

namespace SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;

public enum HiringPaymentStatus : short
{
    [Description("Checking apprentice is a new employee")]
    PreEmploymentVerificationInProgress = 1,

    [Description("Checking apprentice is a new employee")]
    PassedPreEmploymentCheck = 2,

    [Description("Not eligible: not a new employee")]
    FailedPreEmploymentCheck = 3,

    [Description("Eligible for first payment")]
    EligibleForFirstPayment = 4,

    [Description("Not eligible: not employed")]
    IneligibleForFirstPayment = 5,

    [Description("Eligible for second payment")]
    EligibleForSecondPayment = 6,

    [Description("Not eligible for second payment: not employed")]
    IneligibleForSecondPayment = 7,

    [Description("Could not complete pre-employment checks:")]
    PreEmploymentVerificationFailed = 8,

    [Description("Could not complete employment checks:")]
    FirstInstalmentEmploymentVerificationFailed = 9,

    [Description("Could not complete employment checks:")]
    SecondInstalmentEmploymentVerificationFailed = 10,

    [Description("Checking eligibility for second payment")]
    CheckingEligibilityForSecondPayment = 11
}
