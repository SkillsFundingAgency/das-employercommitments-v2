using SFA.DAS.CommitmentsV2.Api.Client;
using SFA.DAS.CommitmentsV2.Api.Types.Responses;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.CommitmentsV2.Types;
using SFA.DAS.EmployerCommitmentsV2.Contracts;
using SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Responses;
using SFA.DAS.EmployerCommitmentsV2.Web.Extensions;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;
using SFA.DAS.Encoding;
using LearningType = SFA.DAS.Common.Domain.Types.LearningType;

namespace SFA.DAS.EmployerCommitmentsV2.Web.Mappers.Apprentice;

public class EditApprenticeshipRequestToViewModelMapper : IMapper<EditApprenticeshipRequest, EditApprenticeshipRequestViewModel>
{
    private readonly ICommitmentsApiClient _commitmentsApiClient;
    private readonly IAcademicYearDateProvider _academicYearDateProvider;
    private readonly ICurrentDateTime _currentDateTime;
    private readonly IEncodingService _encodingService;
    private readonly IApprovalsApiClient _apiClient;

    public EditApprenticeshipRequestToViewModelMapper(ICommitmentsApiClient commitmentsApiClient, IAcademicYearDateProvider academicYearDateProvider, ICurrentDateTime currentDateTime, IEncodingService encodingService, IApprovalsApiClient apiClient)
    {
        _commitmentsApiClient = commitmentsApiClient;
        _academicYearDateProvider = academicYearDateProvider;
        _currentDateTime = currentDateTime;
        _encodingService = encodingService;
        _apiClient = apiClient;
    }

    public async Task<EditApprenticeshipRequestViewModel> Map(EditApprenticeshipRequest source)
    {
        var editApprenticeshipTask = _apiClient.GetEditApprenticeship(source.AccountId, source.ApprenticeshipId);
        var apprenticeshipTask = _commitmentsApiClient.GetApprenticeship(source.ApprenticeshipId, CancellationToken.None);
        var priceEpisodesTask = _commitmentsApiClient.GetPriceEpisodes(source.ApprenticeshipId, CancellationToken.None);
        var accountDetailsTask = _commitmentsApiClient.GetAccount(source.AccountId);

        await Task.WhenAll(editApprenticeshipTask, apprenticeshipTask, accountDetailsTask, priceEpisodesTask);

        var apprenticeship = apprenticeshipTask.Result;
        var editApprenticeship = editApprenticeshipTask.Result;
        var accountDetails = accountDetailsTask.Result;
        var priceEpisodes = priceEpisodesTask.Result;

        var isLockedForUpdate = IsLiveAndHasHadDataLockSuccess(apprenticeship)
                                ||
                                IsLiveAndIsNotWithInFundingPeriod(apprenticeship)
                                ||
                                IsPausedAndHasHadDataLockSuccess(apprenticeship)
                                ||
                                IsPausedAndIsNotWithInFundingPeriod(apprenticeship)
                                ||
                                IsPausedAndHasHadDataLockSuccessAndIsFundedByTransfer(apprenticeship, editApprenticeship.IsFundedByTransfer)
                                ||
                                IsWaitingToStartAndHasHadDataLockSuccessAndIsFundedByTransfer(apprenticeship, editApprenticeship.IsFundedByTransfer)
                                ||
                                IsAppUnitAndHasHadDataLockSuccess(editApprenticeship, apprenticeship);

        var result = new EditApprenticeshipRequestViewModel(apprenticeship.DateOfBirth, apprenticeship.StartDate, apprenticeship.EndDate, apprenticeship.EmploymentEndDate)
        {
            FirstName = apprenticeship.FirstName,
            LastName = apprenticeship.LastName,
            Email = apprenticeship.Email,
            ULN = apprenticeship.Uln,
            DeliveryModel = apprenticeship.DeliveryModel,
            CourseCode = apprenticeship.CourseCode,
            Version = apprenticeship.Version,
            Option = apprenticeship.Option == string.Empty ? "TBC" : apprenticeship.Option,
            Cost = priceEpisodes.PriceEpisodes.GetPrice(),
            EmployerReference = apprenticeship.EmployerReference,
            IsContinuation = apprenticeship.IsContinuation,
            IsLockedForUpdate = isLockedForUpdate,
            IsUpdateLockedForStartDateAndCourse = editApprenticeship.IsFundedByTransfer && !apprenticeship.HasHadDataLockSuccess,
            IsEndDateLockedForUpdate = IsEndDateLocked(isLockedForUpdate, apprenticeship.HasHadDataLockSuccess, apprenticeship.Status, editApprenticeship.LearningType),
            TrainingName = apprenticeship.CourseName,
            HashedApprenticeshipId = source.ApprenticeshipHashedId,
            AccountHashedId = source.AccountHashedId,
            EmailAddressConfirmedByApprentice = apprenticeship.EmailAddressConfirmedByApprentice,
            EmailShouldBePresent = apprenticeship.EmailShouldBePresent,
            EmploymentPrice = apprenticeship.EmploymentPrice,
            ProviderId = apprenticeship.ProviderId,
            AccountLegalEntityHashedId = _encodingService.Encode(apprenticeship.AccountLegalEntityId, EncodingType.PublicAccountLegalEntityId),
            HasMultipleDeliveryModelOptions = editApprenticeship.HasMultipleDeliveryModelOptions,
            CacheKey = source.CacheKey,
            LearningType = editApprenticeship.LearningType,
            LockedManualFieldsAndFeatures = editApprenticeship.LockedManualFieldsAndFeatures ?? new List<ManualFieldOrFeature>()
        };

        return result;
    }

    private bool IsPausedAndHasHadDataLockSuccessAndIsFundedByTransfer(GetApprenticeshipResponse apprenticeship, bool isFundedByTransfer)
    {
        if (CheckWaitingToStart(apprenticeship)) return isFundedByTransfer && HasHadDataLockSuccess(apprenticeship) && IsPaused(apprenticeship); else return false;
    }

    private bool IsPausedAndHasHadDataLockSuccess(GetApprenticeshipResponse apprenticeship)
    {
        if (!CheckWaitingToStart(apprenticeship)) return IsPaused(apprenticeship) && HasHadDataLockSuccess(apprenticeship); else return false;
    }

    private bool IsPausedAndIsNotWithInFundingPeriod(GetApprenticeshipResponse apprenticeship)
    {
        if (!CheckWaitingToStart(apprenticeship)) return IsPaused(apprenticeship) && !IsWithInFundingPeriod(apprenticeship.StartDate.Value); else return false;
    }

    private static bool IsPaused(GetApprenticeshipResponse apprenticeship)
    {
        return apprenticeship.Status == ApprenticeshipStatus.Paused;
    }

    private bool CheckWaitingToStart(GetApprenticeshipResponse apprenticeship)
    {
        return apprenticeship.StartDate.Value > new DateTime(_currentDateTime.UtcNow.Year, _currentDateTime.UtcNow.Month, 1);
    }

    private static bool IsWaitingToStartAndHasHadDataLockSuccessAndIsFundedByTransfer(GetApprenticeshipResponse apprenticeship, bool isFundedByTransfer)
    {
        return isFundedByTransfer
               && HasHadDataLockSuccess(apprenticeship)
               && IsWaitingToStart(apprenticeship);
    }

    private static bool IsLiveAndHasHadDataLockSuccess(GetApprenticeshipResponse apprenticeship)
    {
        return IsLive(apprenticeship) && HasHadDataLockSuccess(apprenticeship);
    }

    private bool IsLiveAndIsNotWithInFundingPeriod(GetApprenticeshipResponse apprenticeship)
    {
        return IsLive(apprenticeship) && !IsWithInFundingPeriod(apprenticeship.StartDate.Value);
    }

    private static bool IsWaitingToStart(GetApprenticeshipResponse apprenticeship)
    {
        return apprenticeship.Status == ApprenticeshipStatus.WaitingToStart;
    }

    private static bool IsLive(GetApprenticeshipResponse apprenticeship)
    {
        return apprenticeship.Status == ApprenticeshipStatus.Live;
    }

    private static bool HasHadDataLockSuccess(GetApprenticeshipResponse apprenticeship)
    {
        return apprenticeship.HasHadDataLockSuccess;
    }

    private static bool IsEndDateLocked(bool isLockedForUpdate, bool hasHadDataLockSuccess, ApprenticeshipStatus status, LearningType? learningType)
    {
        var result = isLockedForUpdate;
        if (hasHadDataLockSuccess && learningType != LearningType.ApprenticeshipUnit)
        {
            result = status == ApprenticeshipStatus.WaitingToStart;
        }

        return result;
    }

    private bool IsWithInFundingPeriod(DateTime trainingStartDate)
    {
        return trainingStartDate >= _academicYearDateProvider.CurrentAcademicYearStartDate ||
               _currentDateTime.UtcNow <= _academicYearDateProvider.LastAcademicYearFundingPeriod;
    }

    private static bool IsAppUnitAndHasHadDataLockSuccess(GetEditApprenticeshipResponse editResponse, GetApprenticeshipResponse apprenticeship)
    {
        return editResponse.LearningType == LearningType.ApprenticeshipUnit && HasHadDataLockSuccess(apprenticeship);
    }
}