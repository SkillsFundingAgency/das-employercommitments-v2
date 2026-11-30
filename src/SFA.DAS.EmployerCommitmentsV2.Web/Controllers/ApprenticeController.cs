using Microsoft.AspNetCore.Authorization;
using SFA.DAS.CommitmentsV2.Api.Client;
using SFA.DAS.CommitmentsV2.Api.Types.Requests;
using SFA.DAS.CommitmentsV2.Api.Types.Validation;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.CommitmentsV2.Types;
using SFA.DAS.Employer.Shared.UI;
using SFA.DAS.Employer.Shared.UI.Attributes;
using SFA.DAS.EmployerCommitmentsV2.Contracts;
using SFA.DAS.EmployerCommitmentsV2.Interfaces;
using SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Requests;
using SFA.DAS.EmployerCommitmentsV2.Web.Authorization;
using SFA.DAS.EmployerCommitmentsV2.Web.Cookies;
using SFA.DAS.EmployerCommitmentsV2.Web.Extensions;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice.Edit;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Shared;
using SFA.DAS.EmployerCommitmentsV2.Web.RouteValues;
using static SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice.WhyStopApprenticeshipViewModel;
using EditEndDateRequest = SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice.EditEndDateRequest;
using GetAllChangeHistoryRequest = SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice.GetAllChangeHistoryRequest;
using LearningType = SFA.DAS.Common.Domain.Types.LearningType;

namespace SFA.DAS.EmployerCommitmentsV2.Web.Controllers;

[Route("{accountHashedId}/apprentices")]
[SetNavigationSection(NavigationSection.ApprenticesHome)]
[Authorize(Policy = nameof(PolicyNames.HasEmployerTransactorOwnerAccount))]
public class ApprenticeController(
    IModelMapper modelMapper,
    Interfaces.ICookieStorageService<IndexRequest> cookieStorage,
    Interfaces.ICookieStorageService<GetAllChangeHistoryRequest> changeHistoryCookieStorage,
    ICommitmentsApiClient commitmentsApiClient,
    ICacheStorageService cacheStorageService,
    ILogger<ApprenticeController> logger,
    IApprovalsApiClient outerApi)
    : Controller
{
    private const string ApprenticeStoppedMessage = "Apprenticeship stopped";
    private const string ApprenticeUpdated = "You have updated apprentice details";
    private const string ApprenticeEditStopDate = "New stop date confirmed";
    private const string ApprenticeEndDateUpdatedOnCompletedRecord = "New planned training finish date confirmed";
    private const string ChangesApprovedMessage = "Changes approved";
    private const string AlertDetailsWhenApproved = "An alert has been sent to the apprentice for them to re-confirm their apprenticeship details on the My apprenticeship service.";
    private const string ChangesRejectedMessage = "Changes rejected";
    private const string ChangesUndoneMessage = "Changes undone";
    private const string ApprenticeEndDateConfirmed = "Current planned end date confirmed ";
    private const string ApprenticeshipApprovalConfirmedNameTempDataKey = "ApprenticeshipApprovalConfirmedName";

    [Route("", Name = RouteNames.ApprenticesIndex)]
    public async Task<IActionResult> Index(IndexRequest request)
    {        
        IndexRequest savedRequest = null;

        if (request.FromSearch)
        {
            savedRequest = cookieStorage.Get(CookieNames.ManageApprentices);

            if (savedRequest != null)
            {
                request = savedRequest;
            }
        }

        if (savedRequest == null)
        {
            cookieStorage.Update(CookieNames.ManageApprentices, request);
        }

        var viewModel = await modelMapper.Map<IndexViewModel>(request);
        viewModel.SortedByHeader();

        return View(viewModel);
    }

    [Route("download", Name = RouteNames.ApprenticesDownload)]
    public async Task<IActionResult> Download(DownloadRequest request)
    {
        var downloadViewModel = await modelMapper.Map<DownloadViewModel>(request);

        return File(downloadViewModel.Content, downloadViewModel.ContentType, downloadViewModel.Name);
    }

    [Route("{apprenticeshipHashedId}/details/editenddate", Name = RouteNames.ApprenticeEditEndDate)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> EditEndDate(EditEndDateRequest request)
    {
        var viewModel = await modelMapper.Map<EditEndDateViewModel>(request);
        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/details/editenddate", Name = RouteNames.ApprenticeEditEndDate)]
    [HttpPost]
    public async Task<IActionResult> EditEndDate(EditEndDateViewModel viewModel)
    {
        var request = await modelMapper.Map<CommitmentsV2.Api.Types.Requests.EditEndDateRequest>(viewModel);
        await commitmentsApiClient.UpdateEndDateOfCompletedRecord(request, CancellationToken.None);

        TempData.AddFlashMessage(ApprenticeEndDateUpdatedOnCompletedRecord,
            TempDataDictionaryExtensions.FlashMessageLevel.Success);

        return RedirectToAction(nameof(ApprenticeshipDetails),
            new ApprenticeshipDetailsRequest
            {
                AccountHashedId = viewModel.AccountHashedId,
                ApprenticeshipHashedId = viewModel.ApprenticeshipHashedId
            });
    }

    [Route("{apprenticeshipHashedId}/details/changestatus")]
    [HttpGet]
    public async Task<IActionResult> ChangeStatus(ChangeStatusRequest request)
    {
        var viewModel = await modelMapper.Map<ChangeStatusRequestViewModel>(request);

        var viewName = "ChangeStatus.Apprenticeship";
        if (viewModel.LearningType == LearningType.ApprenticeshipUnit)
        {
            viewName = "ChangeStatus.ApprenticeshipUnit";
        }

        return View(viewName, viewModel);
    }

    [Route("{apprenticeshipHashedId}/details/changestatus")]
    [HttpPost]
    public IActionResult ChangeStatus(ChangeStatusRequestViewModel viewModel)
    {
        switch (viewModel.SelectedStatusChange)
        {
            case ChangeStatusType.Stop:
                var redirectToActionName = viewModel.CurrentStatus == ApprenticeshipStatus.WaitingToStart
                    ? nameof(HasTheApprenticeBeenMadeRedundant)
                    : nameof(WhyStopApprenticeship);
                return RedirectToAction(redirectToActionName,
                    new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });

            default:
                return RedirectToAction(nameof(ApprenticeshipDetails),
                    new ApprenticeshipDetailsRequest
                    {
                        AccountHashedId = viewModel.AccountHashedId,
                        ApprenticeshipHashedId = viewModel.ApprenticeshipHashedId
                    });
        }
    }

    [Route("{apprenticeshipHashedId}/change-provider", Name = RouteNames.ChangeProviderInform)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> ChangeProviderInform(ChangeProviderInformRequest request)
    {
        var viewModel = await modelMapper.Map<ChangeProviderInformViewModel>(request);

        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/change-provider/stopped-error", Name = RouteNames.ApprenticeNotStoppedError)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public IActionResult ApprenticeNotStoppedError()
    {
        return View();
    }

    [HttpGet]
    [Route("{apprenticeshipHashedId}/change-provider/select-provider", Name = RouteNames.EnterNewTrainingProvider)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> EnterNewTrainingProvider(ChangeOfProviderRequest request)
    {
        var viewModel = await modelMapper.Map<EnterNewTrainingProviderViewModel>(request);

        if (request.Edit.GetValueOrDefault())
        {
            ViewBag.BackUrl = Url.Link(RouteNames.ConfirmDetailsAndSendRequest, request);
        }
        else
        {
            ViewBag.BackUrl = Url.Link(RouteNames.ChangeProviderInform, request);
        }

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/change-provider/select-provider", Name = RouteNames.EnterNewTrainingProvider)]
    public async Task<IActionResult> EnterNewTrainingProvider(EnterNewTrainingProviderViewModel vm)
    {
        var request = await modelMapper.Map<ChangeOfProviderRequest>(vm);

        if (vm.Edit)
        {
            return RedirectToRoute(RouteNames.ConfirmDetailsAndSendRequest, request);
        }

        return RedirectToRoute(RouteNames.WhoWillEnterTheDetails, request);
    }

    [Route("{apprenticeshipHashedId}/change-provider/who-enter-details", Name = RouteNames.WhoWillEnterTheDetails)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> WhoWillEnterTheDetails(ChangeOfProviderRequest request)
    {
        var viewModel = await modelMapper.Map<WhoWillEnterTheDetailsViewModel>(request);
        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/change-provider/who-enter-details", Name = RouteNames.WhoWillEnterTheDetails)]
    public async Task<IActionResult> WhoWillEnterTheDetails(WhoWillEnterTheDetailsViewModel vm)
    {
        var request = await modelMapper.Map<ChangeOfProviderRequest>(vm);

        return RedirectToRoute(vm.EmployerWillAdd == true
                ? RouteNames.WhatIsTheNewStartDate
                : RouteNames.SendRequestNewTrainingProvider
            , request);
    }

    [HttpGet]
    [Route("{apprenticeshipHashedId}/change-provider/start-date", Name = RouteNames.WhatIsTheNewStartDate)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> WhatIsTheNewStartDate(ChangeOfProviderRequest request)
    {
        var viewModel = await modelMapper.Map<WhatIsTheNewStartDateViewModel>(request);

        if (request.Edit.GetValueOrDefault())
        {
            ViewBag.BackUrl = Url.Link(RouteNames.ConfirmDetailsAndSendRequest, request);
        }
        else
        {
            ViewBag.BackUrl = Url.Link(RouteNames.WhoWillEnterTheDetails,
                new
                {
                    request.AccountHashedId,
                    request.ApprenticeshipHashedId,
                    request.EmployerWillAdd,
                    request.ProviderName,
                    request.ProviderId
                });
        }

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/change-provider/start-date", Name = RouteNames.WhatIsTheNewStartDate)]
    public async Task<IActionResult> WhatIsTheNewStartDate(WhatIsTheNewStartDateViewModel vm)
    {
        var request = await modelMapper.Map<ChangeOfProviderRequest>(vm);

        return RedirectToRoute(vm.Edit
                ? RouteNames.ConfirmDetailsAndSendRequest
                : RouteNames.WhatIsTheNewEndDate
            , request);
    }

    [HttpGet]
    [Route("{apprenticeshipHashedId}/change-provider/end-date", Name = RouteNames.WhatIsTheNewEndDate)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> WhatIsTheNewEndDate(ChangeOfProviderRequest request)
    {
        var viewModel = await modelMapper.Map<WhatIsTheNewEndDateViewModel>(request);

        if (request.Edit.GetValueOrDefault())
        {
            ViewBag.BackUrl = Url.Link(RouteNames.ConfirmDetailsAndSendRequest, request);
        }
        else
        {
            ViewBag.BackUrl = Url.Link(RouteNames.WhatIsTheNewStartDate,
                new
                {
                    request.AccountHashedId,
                    request.ApprenticeshipHashedId,
                    request.EmployerWillAdd,
                    request.ProviderId,
                    request.ProviderName,
                    request.NewStartMonth,
                    request.NewStartYear
                });
        }

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/change-provider/end-date", Name = RouteNames.WhatIsTheNewEndDate)]
    public async Task<IActionResult> WhatIsTheNewEndDate(WhatIsTheNewEndDateViewModel viewModel)
    {
        var request = await modelMapper.Map<ChangeOfProviderRequest>(viewModel);

        return RedirectToRoute(viewModel.Edit
                ? RouteNames.ConfirmDetailsAndSendRequest
                : RouteNames.WhatIsTheNewPrice
            , request);
    }

    [HttpGet]
    [Route("{apprenticeshipHashedId}/change-provider/price", Name = RouteNames.WhatIsTheNewPrice)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> WhatIsTheNewPrice(ChangeOfProviderRequest request)
    {
        var viewModel = await modelMapper.Map<WhatIsTheNewPriceViewModel>(request);

        if (request.Edit.GetValueOrDefault())
        {
            ViewBag.BackUrl = Url.Link(RouteNames.ConfirmDetailsAndSendRequest, request);
        }
        else
        {
            ViewBag.BackUrl = Url.Link(RouteNames.WhatIsTheNewEndDate,
                new
                {
                    request.AccountHashedId,
                    request.ApprenticeshipHashedId,
                    request.EmployerWillAdd,
                    request.ProviderId,
                    request.ProviderName,
                    request.NewStartMonth,
                    request.NewStartYear,
                    request.NewEndMonth,
                    request.NewEndYear
                });
        }

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/change-provider/price", Name = RouteNames.WhatIsTheNewPrice)]
    public async Task<IActionResult> WhatIsTheNewPrice(WhatIsTheNewPriceViewModel viewModel)
    {
        var request = await modelMapper.Map<ChangeOfProviderRequest>(viewModel);
        return RedirectToRoute(RouteNames.ConfirmDetailsAndSendRequest, request);
    }

    [HttpGet]
    [Route("{apprenticeshipHashedId}/change-provider/confirm-details", Name = RouteNames.ConfirmDetailsAndSendRequest)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> ConfirmDetailsAndSendRequestPage(ChangeOfProviderRequest request)
    {
        var viewModel = await modelMapper.Map<ConfirmDetailsAndSendViewModel>(request);

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/change-provider/confirm-details", Name = RouteNames.ConfirmDetailsAndSendRequest)]
    public async Task<IActionResult> ConfirmDetailsAndSendRequestPage(ConfirmDetailsAndSendViewModel viewModel)
    {
        try
        {
            var apiRequest = await modelMapper.Map<CreateChangeOfPartyRequestRequest>(viewModel);
            await commitmentsApiClient.CreateChangeOfPartyRequest(viewModel.ApprenticeshipId, apiRequest);
            return RedirectToRoute(RouteNames.ChangeProviderRequestedConfirmation, new
            {
                viewModel.AccountHashedId,
                viewModel.ApprenticeshipHashedId,
                viewModel.ProviderId,
                viewModel.StoppedDuringCoP
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed '{ControllerName}.{ActionName}'.",
                nameof(ApprenticeController),
                nameof(ConfirmDetailsAndSendRequestPage));

            return RedirectToAction("Error", "Error");
        }
    }

    [HttpGet]
    [Route("{apprenticeshipHashedId}/change-provider/cancel", Name = RouteNames.CancelChangeOfProviderRequest)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> CancelChangeOfProviderRequest(ChangeOfProviderRequest request)
    {
        var viewModel = await modelMapper.Map<CancelChangeOfProviderRequestViewModel>(request);

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/change-provider/cancel", Name = RouteNames.CancelChangeOfProviderRequest)]
    public async Task<IActionResult> CancelChangeOfProviderRequest(CancelChangeOfProviderRequestViewModel viewModel)
    {
        if (viewModel.CancelRequest.Value)
        {
            return RedirectToRoute(RouteNames.ApprenticeDetail, new { viewModel.ApprenticeshipHashedId, viewModel.AccountHashedId });
        }

        var request = await modelMapper.Map<ChangeOfProviderRequest>(viewModel);

        return RedirectToRoute(RouteNames.ConfirmDetailsAndSendRequest, request);
    }

    [Route("{apprenticeshipHashedId}/change-provider/send-request", Name = RouteNames.SendRequestNewTrainingProvider)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> SendRequestNewTrainingProvider(SendNewTrainingProviderRequest request)
    {
        var viewModel = await modelMapper.Map<SendNewTrainingProviderViewModel>(request);
        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/change-provider/send-request", Name = RouteNames.SendRequestNewTrainingProvider)]
    public async Task<IActionResult> SendRequestNewTrainingProvider(SendNewTrainingProviderViewModel request)
    {
        if (request.Confirm.Value)
        {
            try
            {
                var apiRequest = await modelMapper.Map<CreateChangeOfPartyRequestRequest>(request);
                await commitmentsApiClient.CreateChangeOfPartyRequest(request.ApprenticeshipId, apiRequest);
                return RedirectToRoute(RouteNames.ChangeProviderRequestedConfirmation,
                    new
                    {
                        request.AccountHashedId,
                        request.ApprenticeshipHashedId,
                        request.ProviderId,
                        request.StoppedDuringCoP,
                        ProviderAddDetails = true
                    });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed '{ControllerName}.{ActionName}'.",
                    nameof(ApprenticeController),
                    nameof(SendRequestNewTrainingProvider));

                return RedirectToAction("Error", "Error");
            }
        }

        return RedirectToAction(nameof(ApprenticeshipDetails),
            new ApprenticeshipDetailsRequest
            { AccountHashedId = request.AccountHashedId, ApprenticeshipHashedId = request.ApprenticeshipHashedId });
    }

    [HttpGet]
    [Route("{apprenticeshipHashedId}/change-provider/change-provider-requested/{providerId}",
        Name = RouteNames.ChangeProviderRequestedConfirmation)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> ChangeProviderRequested(ChangeProviderRequestedConfirmationRequest request)
    {
        var viewModel = await modelMapper.Map<ChangeProviderRequestedConfirmationViewModel>(request);

        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/view-changes", Name = RouteNames.ViewChanges)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> ViewChanges(ViewChangesRequest request)
    {
        var viewModel = await modelMapper.Map<ViewChangesViewModel>(request);

        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/details/stop", Name = RouteNames.WhenToApplyStopApprentice)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [HttpGet]
    public async Task<IActionResult> StopApprenticeship(StopRequest request)
    {
        var viewModel = await modelMapper.Map<StopRequestViewModel>(request);
        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/details/stop")]
    [HttpPost]
    public IActionResult StopApprenticeship(StopRequestViewModel viewModel)
    {
        return RedirectToAction(nameof(HasTheApprenticeBeenMadeRedundant),
            new
            {
                viewModel.AccountHashedId,
                viewModel.ApprenticeshipHashedId,
                viewModel.IsCoPJourney,
                viewModel.StopMonth,
                viewModel.StopYear
            });
    }

    [Route("{apprenticeshipHashedId}/details/madeRedundant", Name = RouteNames.HasTheApprenticeBeenMadeRedundant)]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [HttpGet]
    public async Task<IActionResult> HasTheApprenticeBeenMadeRedundant(MadeRedundantRequest request)
    {
        var viewModel = await modelMapper.Map<MadeRedundantViewModel>(request);
        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/details/madeRedundant")]
    [HttpPost]
    public IActionResult HasTheApprenticeBeenMadeRedundant(MadeRedundantViewModel viewModel)
    {
        return RedirectToAction(nameof(ConfirmStop),
            new
            {
                viewModel.AccountHashedId,
                viewModel.ApprenticeshipHashedId,
                viewModel.IsCoPJourney,
                viewModel.StopMonth,
                viewModel.StopYear,
                viewModel.MadeRedundant
            });
    }

    [Route("{apprenticeshipHashedId}/details/whystopapprenticeship")]
    [HttpGet]
    public async Task<IActionResult> WhyStopApprenticeship(WhyStopApprenticeshipRequest request)
    {
        var viewModel = await modelMapper.Map<WhyStopApprenticeshipViewModel>(request);
        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/details/whystopapprenticeship", Name = RouteNames.WhyStopApprenticeship)]
    [HttpPost]
    public IActionResult WhyStopApprenticeship(WhyStopApprenticeshipViewModel viewModel)
    {
        switch (viewModel.SelectedStatusChange)
        {
            case StopStatusReason.LeftEmployment:
                return RedirectToAction(nameof(StopApprenticeship),
                    new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });

            case StopStatusReason.ChangeProvider:
                return RedirectToAction(nameof(StopApprenticeship),
                    new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });

            case StopStatusReason.TrainingEnded:
                return RedirectToAction(nameof(ApprenticeshipNotEnded),
                    new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });

            case StopStatusReason.Withdrawn:
                return RedirectToAction(nameof(StopApprenticeship),
                    new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });

            case StopStatusReason.ProviderCorrectsApprenticeRecord:
                return RedirectToAction(nameof(StopApprenticeship),
                    new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });

            case StopStatusReason.NeverStarted:
                return RedirectToAction(nameof(ApprenticeshipNeverStarted),
                    new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });

            default:
                return RedirectToAction(nameof(ApprenticeshipDetails),
                    new ApprenticeshipDetailsRequest
                    {
                        AccountHashedId = viewModel.AccountHashedId,
                        ApprenticeshipHashedId = viewModel.ApprenticeshipHashedId
                    });
        }
    }

    [Route("{apprenticeshipHashedId}/details/apprenticeshipneverstarted")]
    [HttpGet]
    public async Task<IActionResult> ApprenticeshipNeverStarted(ApprenticeshipNeverStartedRequest request)
    {
        var viewModel = await modelMapper.Map<ApprenticeshipNeverStartedViewModel>(request);
        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/details/apprenticeshipneverstarted", Name = RouteNames.ApprenticeshipNeverStarted)]
    [HttpPost]
    public IActionResult ApprenticeshipNeverStarted(ApprenticeshipNeverStartedViewModel viewModel)
    {
        return RedirectToAction(nameof(HasTheApprenticeBeenMadeRedundant),
            new
            {
                viewModel.AccountHashedId,
                viewModel.ApprenticeshipHashedId,
                viewModel.IsCoPJourney,
                viewModel.StopMonth,
                viewModel.StopYear
            });
    }

    [Route("{apprenticeshipHashedId}/details/apprenticeshipnotended")]
    [HttpGet]
    public async Task<IActionResult> ApprenticeshipNotEnded(ApprenticeshipNotEndedRequest request)
    {
        var viewModel = await modelMapper.Map<ApprenticeshipNotEndedViewModel>(request);
        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/details/confirmStop")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [HttpGet]
    public async Task<IActionResult> ConfirmStop(ConfirmStopRequest request)
    {
        var viewModel = await modelMapper.Map<ConfirmStopRequestViewModel>(request);
        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/details/confirmStop")]
    [HttpPost]
    public async Task<IActionResult> ConfirmStop(ConfirmStopRequestViewModel viewModel)
    {
        if (viewModel.StopConfirmed.HasValue && viewModel.StopConfirmed.Value)
        {
            var stopApprenticeshipRequest = await modelMapper.Map<StopApprenticeshipRequest>(viewModel);

            await commitmentsApiClient.StopApprenticeship(viewModel.ApprenticeshipId, stopApprenticeshipRequest,
                CancellationToken.None);

            if (viewModel.IsCoPJourney)
            {
                return RedirectToAction(nameof(ApprenticeshipStoppedInform), new
                {
                    viewModel.AccountHashedId,
                    viewModel.ApprenticeshipHashedId,
                    StoppedDuringCoP = true
                });
            }

            TempData.AddFlashMessage(ApprenticeStoppedMessage, TempDataDictionaryExtensions.FlashMessageLevel.Success);
        }

        return RedirectToAction(nameof(ApprenticeshipDetails),
            new ApprenticeshipDetailsRequest
            {
                AccountHashedId = viewModel.AccountHashedId,
                ApprenticeshipHashedId = viewModel.ApprenticeshipHashedId
            });
    }

    [Route("{apprenticeshipHashedId}/change-provider/apprenticeshipStopped")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [HttpGet]
    public IActionResult ApprenticeshipStoppedInform(ApprenticeshipStopInformRequest request)
    {
        var viewModel = new ApprenticeshipStopInformViewModel
        {
            ApprenticeshipHashedId = request.ApprenticeshipHashedId,
            AccountHashedId = request.AccountHashedId
        };

        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/payments", Name = RouteNames.ChangePayments)]
    [HttpGet]
    public async Task<IActionResult> ChangePayments(ChangePaymentsRequest request)
    {
        var viewModel = await modelMapper.Map<ChangePaymentsRequestViewModel>(request);
        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/payments")]
    [HttpPost]
    public async Task<IActionResult> ChangePayments(ChangePaymentsRequestViewModel viewModel)
    {
        if (!ModelState.IsValid)
        {
            return View(viewModel);
        }

        if (viewModel.ChangeConfirmed.HasValue && viewModel.ChangeConfirmed.Value)
        {
            var apimRequest = await modelMapper.Map<ChangePaymentsApimRequest>(viewModel);
            await outerApi.ChangePayments(viewModel.AccountId, viewModel.ApprenticeshipId, apimRequest, CancellationToken.None);

            var confirmationRoute = viewModel.FreezeStatus
                ? RouteNames.PaymentsResumedConfirmation
                : RouteNames.PaymentsPausedConfirmation;

            return RedirectToRoute(confirmationRoute, new
            {
                viewModel.AccountHashedId,
                viewModel.ApprenticeshipHashedId
            });
        }

        return RedirectToAction(nameof(ApprenticeshipDetails),
            new ApprenticeshipDetailsRequest
            {
                AccountHashedId = viewModel.AccountHashedId,
                ApprenticeshipHashedId = viewModel.ApprenticeshipHashedId
            });
    }

    [Route("{apprenticeshipHashedId}/payments/paused", Name = RouteNames.PaymentsPausedConfirmation)]
    [HttpGet]
    public IActionResult PaymentsPausedConfirmation(ChangePaymentsConfirmationRequest request)
    {
        return View(new ChangePaymentsConfirmationViewModel
        {
            AccountHashedId = request.AccountHashedId,
            ApprenticeshipHashedId = request.ApprenticeshipHashedId
        });
    }

    [Route("{apprenticeshipHashedId}/payments/resumed", Name = RouteNames.PaymentsResumedConfirmation)]
    [HttpGet]
    public IActionResult PaymentsResumedConfirmation(ChangePaymentsConfirmationRequest request)
    {
        return View(new ChangePaymentsConfirmationViewModel
        {
            AccountHashedId = request.AccountHashedId,
            ApprenticeshipHashedId = request.ApprenticeshipHashedId
        });
    }

    [HttpGet]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [Route("{apprenticeshipHashedId}/details", Name = RouteNames.ApprenticeDetail)]
    public async Task<IActionResult> ApprenticeshipDetails(ApprenticeshipDetailsRequest request)
    {
        var viewModel = await modelMapper.Map<ApprenticeshipDetailsRequestViewModel>(request);
        return View("details", viewModel);
    }

    [HttpGet]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [Route("{apprenticeshipHashedId}/details/editstopdate", Name = "EditStopDateOption")]
    public async Task<ActionResult> EditStopDate(EditStopDateRequest request)
    {
        var viewModel = await modelMapper.Map<EditStopDateViewModel>(request);
        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/details/editstopdate", Name = "PostEditStopDate")]
    public async Task<ActionResult> UpdateApprenticeshipStopDate(EditStopDateViewModel viewModel)
    {
        var request = await modelMapper.Map<ApprenticeshipStopDateRequest>(viewModel);

        await commitmentsApiClient.UpdateApprenticeshipStopDate(viewModel.ApprenticeshipId, request,
            CancellationToken.None);

        TempData.AddFlashMessage(ApprenticeEditStopDate, TempDataDictionaryExtensions.FlashMessageLevel.Success);

        return RedirectToAction(nameof(ApprenticeshipDetails),
            new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });
    }

    [HttpGet]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [Route("{apprenticeshipHashedId}/edit")]
    public async Task<IActionResult> EditApprenticeship(EditApprenticeshipRequest request)
    {
        EditApprenticeshipRequestViewModel viewModel;

        if (request.CacheKey != null && request.CacheKey != Guid.Empty)
        {
            viewModel = await GetStoredEditApprenticeshipRequestViewModelFromCache(request.CacheKey)
                        ?? await modelMapper.Map<EditApprenticeshipRequestViewModel>(request);
        }
        else
        {
            viewModel = await modelMapper.Map<EditApprenticeshipRequestViewModel>(request);
            viewModel.CacheKey = Guid.NewGuid();
        }

        if (viewModel.LearningType == LearningType.ApprenticeshipUnit)
        {
            return View("EditApprenticeshipForAppUnit", viewModel);
        }

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/edit", Name = RouteNames.EditApprenticeship)]
    public async Task<IActionResult> EditApprenticeship(string changeCourse, string changeDeliveryModel,
        EditApprenticeshipRequestViewModel viewModel)
    {
        var cacheKey = Guid.Empty;
        if (changeCourse == "Edit" || changeDeliveryModel == "Edit")
        {
            cacheKey = await StoreEditApprenticeshipRequestViewModelInCache(viewModel, viewModel.CacheKey);
            return RedirectToAction(changeCourse == "Edit" ? nameof(SelectCourseForEdit) : nameof(SelectDeliveryModelForEdit),
                new { apprenticeshipHashedId = viewModel.HashedApprenticeshipId, viewModel.AccountHashedId, cacheKey });
        }

        var request = await modelMapper.Map<ValidateEditApprenticeshipRequest>(viewModel);

        var response = await outerApi.EditApprenticeship(viewModel.AccountId, viewModel.ApprenticeshipId, request);

        viewModel.HasOptions = response.HasOptions;
        viewModel.Version = response.Version;

        viewModel.Option = response.CourseOrStartDateChange ? null : viewModel.Option;

        cacheKey = await StoreEditApprenticeshipRequestViewModelInCache(viewModel, viewModel.CacheKey);

        return RedirectToAction(viewModel.HasOptions
                ? nameof(ChangeOption)
                : nameof(ConfirmEditApprenticeship)
            , new { apprenticeshipHashedId = viewModel.HashedApprenticeshipId, accountHashedId = viewModel.AccountHashedId, cacheKey });
    }

    [HttpGet]
    [Route("{apprenticeshipHashedId}/edit/select-course")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> SelectCourseForEdit(EditApprenticeshipRequest request)
    {
        var draft = await GetStoredEditApprenticeshipRequestViewModelFromCache(request.CacheKey);
        var model = await modelMapper.Map<SelectCourseViewModel>(draft);
        return View("SelectCourse", model);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/edit/select-course")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> SetCourseForEdit(SelectCourseViewModel model)
    {
        if (string.IsNullOrEmpty(model.CourseCode))
        {
            throw new CommitmentsApiModelException(new List<ErrorDetail>
                { new(nameof(model.CourseCode), "You must select a training course") });
        }

        var draft = await GetStoredEditApprenticeshipRequestViewModelFromCache(model.CacheKey);
        if (draft.CourseCode != model.CourseCode)
        {
            var courseDetails = await commitmentsApiClient.GetTrainingProgramme(model.CourseCode);
            draft.TrainingName = courseDetails.TrainingProgramme.Name;
            draft.Version = courseDetails.TrainingProgramme.Version;
        }
        draft.CourseCode = model.CourseCode;

        await StoreEditApprenticeshipRequestViewModelInCache(draft, model.CacheKey);

        return RedirectToAction(nameof(SelectDeliveryModelForEdit), new { model.ApprenticeshipHashedId, model.AccountHashedId, model.CacheKey });
    }

    [HttpGet]
    [Route("{apprenticeshipHashedId}/edit/select-delivery-model")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> SelectDeliveryModelForEdit(EditApprenticeshipRequest request)
    {
        var draft = await GetStoredEditApprenticeshipRequestViewModelFromCache(request.CacheKey);
        var model = await modelMapper.Map<EditApprenticeshipDeliveryModelViewModel>(draft);

        if (model.DeliveryModels.Count > 1)
        {
            return View("SelectDeliveryModel", model);
        }

        draft.DeliveryModel = (DeliveryModel)model.DeliveryModels.FirstOrDefault();
        var cacheKey = await StoreEditApprenticeshipRequestViewModelInCache(draft, request.CacheKey);

        return RedirectToAction("EditApprenticeship", new { request.AccountHashedId, request.ApprenticeshipHashedId, cacheKey });
    }

    [HttpPost]
    [Route("{ApprenticeshipHashedId}/edit/select-delivery-model")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    public async Task<IActionResult> SetDeliveryModelForEdit(EditApprenticeshipDeliveryModelViewModel model)
    {
        if (model.DeliveryModel == null)
        {
            throw new CommitmentsApiModelException(new List<ErrorDetail> { new("DeliveryModel", "You must select the apprenticeship delivery model") });
        }

        var draft = await GetStoredEditApprenticeshipRequestViewModelFromCache(model.CacheKey);
        draft.DeliveryModel = (DeliveryModel)model.DeliveryModel.Value;

        var cacheKey = await StoreEditApprenticeshipRequestViewModelInCache(draft, draft.CacheKey);

        return RedirectToAction(nameof(EditApprenticeship), new { apprenticeshipHashedId = draft.HashedApprenticeshipId, draft.AccountHashedId, cacheKey });
    }

    [HttpGet]
    [Route("{apprenticeshipHashedId}/change-version", Name = RouteNames.ChangeVersion)]
    public async Task<IActionResult> ChangeVersion(ChangeVersionRequest request)
    {
        var viewModel = await modelMapper.Map<ChangeVersionViewModel>(request);

        // Get Edit Model if it exists to pre-select version if navigating back
        var editApprenticeViewModel = await GetStoredEditApprenticeshipRequestViewModelFromCache(request.CacheKey);

        if (editApprenticeViewModel != null && !string.IsNullOrWhiteSpace(editApprenticeViewModel.Version))
        {
            viewModel.SelectedVersion = editApprenticeViewModel.Version;
        }

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/change-version")]
    public async Task<IActionResult> ChangeVersion(ChangeVersionViewModel changeVersionViewModel)
    {
        var editRequestViewModel = await modelMapper.Map<EditApprenticeshipRequestViewModel>(changeVersionViewModel);
        var cacheKey = await StoreEditApprenticeshipRequestViewModelInCache(editRequestViewModel, changeVersionViewModel.CacheKey);

        return RedirectToAction(editRequestViewModel.HasOptions
                ? nameof(ChangeOption)
                : nameof(ConfirmEditApprenticeship)
            , new
            {
                apprenticeshipHashedId = changeVersionViewModel.ApprenticeshipHashedId,
                accountHashedId = changeVersionViewModel.AccountHashedId,
                cacheKey
            });
    }

    [HttpGet]
    [Route("{apprenticeshipHashedId}/change-option", Name = RouteNames.ChangeOption)]
    public async Task<IActionResult> ChangeOption(ChangeOptionRequest request)
    {
        var viewModel = await modelMapper.Map<ChangeOptionViewModel>(request);

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/change-option")]
    public async Task<IActionResult> ChangeOption(ChangeOptionViewModel viewModel)
    {
        var editViewModel = await modelMapper.Map<EditApprenticeshipRequestViewModel>(viewModel);
        var cacheKey = await StoreEditApprenticeshipRequestViewModelInCache(editViewModel, viewModel.CacheKey);

        return RedirectToAction("ConfirmEditApprenticeship",
            new
            {
                apprenticeshipHashedId = viewModel.ApprenticeshipHashedId,
                accountHashedId = viewModel.AccountHashedId,
                cacheKey
            });
    }

    [HttpGet]
    [Route("{apprenticeshipHashedId}/cancel-change-of-circumstance",
        Name = RouteNames.CancelInProgressChangeOfCircumstance)]
    public async Task<IActionResult> CancelChangeOfCircumstance(CancelChangeOfCircumstanceRequest request)
    {
        await DeleteEditApprenticeshipRequestViewModelInCache(request.CacheKey);

        return RedirectToAction(nameof(ApprenticeshipDetails),
            new { request.AccountHashedId, request.ApprenticeshipHashedId });
    }

    [HttpGet]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [Route("{apprenticeshipHashedId}/edit/confirm")]
    public async Task<IActionResult> ConfirmEditApprenticeship(Models.Apprentice.ConfirmEditApprenticeshipRequest request)
    {
        var editApprenticeshipRequestViewModel = await GetStoredEditApprenticeshipRequestViewModelFromCache(request.CacheKey);

        var viewModel = await modelMapper.Map<ConfirmEditApprenticeshipViewModel>(editApprenticeshipRequestViewModel);

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/edit/confirm")]
    public async Task<IActionResult> ConfirmEditApprenticeship(ConfirmEditApprenticeshipViewModel viewModel)
    {
        if (viewModel.ConfirmChanges.Value)
        {
            var request = await modelMapper.Map<SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Requests.ConfirmEditApprenticeshipRequest>(viewModel);
            var result = await outerApi.ConfirmEditApprenticeship(viewModel.AccountId, viewModel.ApprenticeshipId, request);

            if (result.NeedReapproval)
            {
                TempData.AddFlashMessage(ApprenticeUpdated,
                    $"Your suggested changes have been sent to {viewModel.ProviderName} for approval.",
                    TempDataDictionaryExtensions.FlashMessageLevel.Success);
            }
            else
            {
                TempData.AddFlashMessage(ApprenticeUpdated, TempDataDictionaryExtensions.FlashMessageLevel.Success);
            }
        }

        await DeleteEditApprenticeshipRequestViewModelInCache(viewModel.CacheKey);

        return RedirectToAction(nameof(ApprenticeshipDetails),
            new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });
    }

    [HttpGet]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [Route("{apprenticeshipHashedId}/changes/review")]
    public async Task<IActionResult> ReviewApprenticeshipUpdates(ReviewApprenticeshipUpdatesRequest request)
    {
        var viewModel = await modelMapper.Map<ReviewApprenticeshipUpdatesViewModel>(request);

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/changes/review")]
    public async Task<IActionResult> ReviewApprenticeshipUpdates(
        [FromServices] IAuthenticationService authenticationService, ReviewApprenticeshipUpdatesViewModel viewModel)
    {
        if (viewModel.ApproveChanges.Value)
        {
            var request = new AcceptApprenticeshipUpdatesRequest
            {
                ApprenticeshipId = viewModel.ApprenticeshipId,
                AccountId = viewModel.AccountId,
                UserInfo = authenticationService.UserInfo
            };

            await commitmentsApiClient.AcceptApprenticeshipUpdates(viewModel.ApprenticeshipId, request);
            TempData.AddFlashMessageWithDetail(ChangesApprovedMessage, AlertDetailsWhenApproved,
                TempDataDictionaryExtensions.FlashMessageLevel.Success);
        }
        else
        {
            var request = new RejectApprenticeshipUpdatesRequest
            {
                ApprenticeshipId = viewModel.ApprenticeshipId,
                AccountId = viewModel.AccountId,
                UserInfo = authenticationService.UserInfo
            };

            await commitmentsApiClient.RejectApprenticeshipUpdates(viewModel.ApprenticeshipId, request);
            TempData.AddFlashMessage(ChangesRejectedMessage, TempDataDictionaryExtensions.FlashMessageLevel.Success);
        }

        return RedirectToAction(nameof(ApprenticeshipDetails),
            new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });
    }

    [HttpGet]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [Route("{apprenticeshipHashedId}/changes/view", Name = RouteNames.ApprenticeViewUpdates)]
    public async Task<IActionResult> ViewApprenticeshipUpdates(ViewApprenticeshipUpdatesRequest request)
    {
        var viewModel = await modelMapper.Map<ViewApprenticeshipUpdatesViewModel>(request);

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/changes/view")]
    public async Task<IActionResult> ViewApprenticeshipUpdates([FromServices] IAuthenticationService authenticationService, ViewApprenticeshipUpdatesViewModel viewModel)
    {
        if (viewModel.UndoChanges.Value)
        {
            var request = new UndoApprenticeshipUpdatesRequest
            {
                ApprenticeshipId = viewModel.ApprenticeshipId,
                AccountId = viewModel.AccountId,
                UserInfo = authenticationService.UserInfo
            };

            await commitmentsApiClient.UndoApprenticeshipUpdates(viewModel.ApprenticeshipId, request);

            TempData.AddFlashMessage(ChangesUndoneMessage, TempDataDictionaryExtensions.FlashMessageLevel.Success);
        }

        return RedirectToAction(nameof(ApprenticeshipDetails),
            new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });
    }

    [HttpGet]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [Route("{apprenticeshipHashedId}/changes/request")]
    public async Task<IActionResult> DataLockRequestChanges(DataLockRequestChangesRequest request)
    {
        var viewModel = await modelMapper.Map<DataLockRequestChangesViewModel>(request);

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/changes/request")]
    public async Task<IActionResult> DataLockRequestChanges(DataLockRequestChangesViewModel viewModel)
    {
        if (!viewModel.AcceptChanges.HasValue)
        {
            return RedirectToAction(nameof(ApprenticeshipDetails),
                new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });
        }

        if (viewModel.AcceptChanges.Value)
        {
            var request = await modelMapper.Map<AcceptDataLocksRequestChangesRequest>(viewModel);
            await commitmentsApiClient.AcceptDataLockChanges(viewModel.ApprenticeshipId, request);
        }
        else
        {
            var request = await modelMapper.Map<RejectDataLocksRequestChangesRequest>(viewModel);
            await commitmentsApiClient.RejectDataLockChanges(viewModel.ApprenticeshipId, request);
        }

        return RedirectToAction(nameof(ApprenticeshipDetails),
            new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });
    }

    [HttpGet]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [Route("{apprenticeshipHashedId}/changes/restart")]
    public async Task<IActionResult> DataLockRequestRestart(DataLockRequestRestartRequest request)
    {
        var viewModel = await modelMapper.Map<DataLockRequestRestartViewModel>(request);

        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/details/resend-email-invitation")]
    [HttpGet]
    public async Task<IActionResult> ResendEmailInvitation([FromServices] IAuthenticationService authenticationService,
        ResendEmailInvitationRequest request)
    {
        try
        {
            await commitmentsApiClient.ResendApprenticeshipInvitation(request.ApprenticeshipId,
                new SaveDataRequest { UserInfo = authenticationService.UserInfo }, CancellationToken.None);

            TempData.AddFlashMessage("The invitation email has been resent.", null,
                TempDataDictionaryExtensions.FlashMessageLevel.Success);
        }
        catch
        {
            // ??
        }

        return RedirectToAction(nameof(ApprenticeshipDetails), new
        {
            request.AccountHashedId,
            request.ApprenticeshipHashedId
        });
    }

    [Route("{apprenticeshipHashedId}/details/confirmHasNotStop")]
    [HttpGet]
    public async Task<IActionResult> ConfirmHasNotStop(ConfirmHasNotStopRequest request)
    {
        var viewModel = await modelMapper.Map<ConfirmHasNotStopViewModel>(request);
        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/details/confirmHasValidEndDate")]
    [HttpGet]
    public async Task<IActionResult> ConfirmHasValidEndDate(ConfirmHasValidEndDateRequest request)
    {
        var viewModel = await modelMapper.Map<ConfirmHasValidEndDateViewModel>(request);
        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/details/confirmHasNotStop")]
    public IActionResult ConfirmHasNotStopChanges(ConfirmHasNotStopViewModel viewModel)
    {
        if (viewModel.StopConfirmed.HasValue)
        {
            if (viewModel.StopConfirmed.Value)
            {
                return RedirectToAction(nameof(StopApprenticeship),
                    new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });
            }

            return RedirectToAction(nameof(ReconfirmHasNotStop),
                new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });
        }

        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/details/confirmHasValidEndDate")]
    public async Task<IActionResult> ConfirmHasValidEndDateChanges(ConfirmHasValidEndDateViewModel viewModel)
    {
        if (viewModel.EndDateConfirmed.Value)
        {
            await commitmentsApiClient.ResolveOverlappingTrainingDateRequest(
                new ResolveApprenticeshipOverlappingTrainingDateRequest
                {
                    ApprenticeshipId = viewModel.ApprenticeshipId,
                    ResolutionType = OverlappingTrainingDateRequestResolutionType.ApprenticeshipEndDateIsCorrect
                }, CancellationToken.None);

            TempData.AddFlashMessageWithDetail(ApprenticeEndDateConfirmed,
                viewModel.EndDate.ToGdsFormatLongMonthNameWithoutDay(),
                TempDataDictionaryExtensions.FlashMessageLevel.Success);

            return RedirectToAction(nameof(ApprenticeshipDetails),
                new ApprenticeshipDetailsRequest
                {
                    AccountHashedId = viewModel.AccountHashedId,
                    ApprenticeshipHashedId = viewModel.ApprenticeshipHashedId
                });
        }

        return RedirectToAction(nameof(EditEndDate),
            new { viewModel.AccountHashedId, viewModel.ApprenticeshipHashedId });
    }

    [Route("{apprenticeshipHashedId}/details/reconfirmHasNotStop")]
    [HttpGet]
    public async Task<IActionResult> ReconfirmHasNotStop(ReConfirmHasNotStopRequest request)
    {
        var viewModel = await modelMapper.Map<ReconfirmHasNotStopViewModel>(request);
        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/details/reconfirmHasNotStop")]
    public async Task<IActionResult> ReconfirmHasNotStopChangesAsync(ReconfirmHasNotStopViewModel viewModel)
    {
        if (viewModel.StopConfirmed.HasValue && viewModel.StopConfirmed.Value)
        {
            await commitmentsApiClient.ResolveOverlappingTrainingDateRequest(
                new ResolveApprenticeshipOverlappingTrainingDateRequest
                {
                    ApprenticeshipId = viewModel.ApprenticeshipId,
                    ResolutionType = OverlappingTrainingDateRequestResolutionType.ApprenticeshipIsStillActive
                }, CancellationToken.None);

            TempData.AddFlashMessage($"Apprenticeship confirmed",
                TempDataDictionaryExtensions.FlashMessageLevel.Success);
        }

        return RedirectToAction(nameof(ApprenticeshipDetails), new
        {
            viewModel.AccountHashedId,
            viewModel.ApprenticeshipHashedId
        });
    }

    [Route("{apprenticeshipHashedId}/details/confirmWhenApprenticeshipStopped")]
    [HttpGet]
    public async Task<IActionResult> ConfirmWhenApprenticeshipStopped(ConfirmWhenApprenticeshipStoppedRequest request)
    {
        var viewModel = await modelMapper.Map<ConfirmWhenApprenticeshipStoppedViewModel>(request);
        return View(viewModel);
    }

    [HttpPost]
    [Route("{apprenticeshipHashedId}/details/confirmWhenApprenticeshipStopped")]
    public async Task<IActionResult> ConfirmWhenApprenticeshipStopped(
        ConfirmWhenApprenticeshipStoppedViewModel viewModel)
    {
        if (viewModel.IsCorrectStopDate.Value)
        {
            await commitmentsApiClient.ResolveOverlappingTrainingDateRequest(
                new ResolveApprenticeshipOverlappingTrainingDateRequest
                {
                    ApprenticeshipId = viewModel.ApprenticeshipId,
                    ResolutionType = OverlappingTrainingDateRequestResolutionType.ApprenticeshipStopDateIsCorrect
                }, CancellationToken.None);

            TempData.AddFlashMessageWithDetail("Current stop date confirmed",
                viewModel.StopDate.ToGdsFormatLongMonthNameWithoutDay(),
                TempDataDictionaryExtensions.FlashMessageLevel.Success);

            return RedirectToAction(nameof(ApprenticeshipDetails), new
            {
                viewModel.AccountHashedId,
                viewModel.ApprenticeshipHashedId
            });
        }

        return RedirectToAction(nameof(EditStopDate), new
        {
            viewModel.AccountHashedId,
            viewModel.ApprenticeshipHashedId
        });
    }

    [Route("{apprenticeshipHashedId}/change-history")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [HttpGet]
    public async Task<IActionResult> ChangeHistory(string apprenticeshipHashedId, ChangeHistoryRequest request)
    {
        request.ApprenticeshipHashedId = apprenticeshipHashedId;
        var viewModel = await modelMapper.Map<ChangeHistoryListViewModel>(request);
        return View(viewModel);
    }

    [Route("change-history", Name = RouteNames.ApprenticesChangeHistory)]
    [HttpGet]
    public async Task<IActionResult> GetAllChangeHistory(GetAllChangeHistoryRequest request)
    {
        GetAllChangeHistoryRequest savedRequest = null;

        if (request.FromSearch)
        {
            savedRequest = changeHistoryCookieStorage.Get(CookieNames.GetAllChangeHistory);

            if (savedRequest != null)
            {
                request = savedRequest;
            }
        }

        if (savedRequest == null)
        {
            changeHistoryCookieStorage.Update(CookieNames.GetAllChangeHistory, request);
        }

        var viewModel = await modelMapper.Map<GetAllChangeHistoryListViewModel>(request);
        viewModel.SortedByHeader();
        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/approvals/{approvalRequestId:guid}")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [HttpGet]
    public IActionResult GetApprenticeshipApprovalRequestLegacy(string accountHashedId, string apprenticeshipHashedId, Guid approvalRequestId)
    {
        return RedirectToAction(nameof(GetApprenticeshipApprovalRequest), new BaseApprenticeshipApprovalRequest
        {
            AccountHashedId = accountHashedId,
            ApprenticeshipHashedId = apprenticeshipHashedId
        });
    }

    [Route("{apprenticeshipHashedId}/approvals/{approvalRequestId:guid}/confirmed")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [HttpGet]
    public IActionResult ApprenticeshipApprovalRequestConfirmedLegacy(string accountHashedId, string apprenticeshipHashedId, Guid approvalRequestId)
    {
        return RedirectToAction(nameof(ApprenticeshipApprovalRequestConfirmed), new BaseApprenticeshipApprovalRequest
        {
            AccountHashedId = accountHashedId,
            ApprenticeshipHashedId = apprenticeshipHashedId
        });
    }

    [Route("{apprenticeshipHashedId}/approvals")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [HttpGet]
    public async Task<IActionResult> GetApprenticeshipApprovalRequest(ApprenticeshipApprovalRequest request)
    {
        var viewModel = await modelMapper.Map<ApprenticeshipApprovalRequestViewModel>(request);

        if (viewModel.HasPendingChanges && !viewModel.ChangeApprovalAllowed)
        {
            ModelState.AddModelError(nameof(ApprenticeshipApprovalRequestViewModel.ChangeApprovalAllowed), "This change no longer exists");
        }

        return View(viewModel);
    }

    [Route("{apprenticeshipHashedId}/approvals")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [HttpPost]
    public async Task<IActionResult> PostApprenticeshipApprovalRequest([FromServices] IAuthenticationService authenticationService, ApprenticeshipApprovalRequestViewModel viewModel)
    {
        var request = new ProcessApprenticeshipApprovalRequest { ApplyChanges = viewModel.ApproveChanges.Value, AccountId = viewModel.AccountId, UserInfo = authenticationService.UserInfo };

        if (viewModel.ApproveChanges == true)
        {
            await outerApi.ProcessCocApproval(viewModel.AccountId, viewModel.ApprenticeshipId, request, CancellationToken.None);
            TempData[ApprenticeshipApprovalConfirmedNameTempDataKey] = viewModel.Name;

            return RedirectToAction(nameof(ApprenticeshipApprovalRequestConfirmed),
                new BaseApprenticeshipApprovalRequest
                {
                    AccountHashedId = viewModel.AccountHashedId,
                    ApprenticeshipHashedId = viewModel.ApprenticeshipHashedId
                });
        }

        if (viewModel.ApproveChanges == false)
        {
            await outerApi.ProcessCocApproval(viewModel.AccountId, viewModel.ApprenticeshipId, request, CancellationToken.None);
            TempData.AddFlashMessage("Changes declined", TempDataDictionaryExtensions.FlashMessageLevel.Success);
        }

        return RedirectToAction(nameof(GetApprenticeshipApprovalRequest),
            new BaseApprenticeshipApprovalRequest
            {
                AccountHashedId = viewModel.AccountHashedId,
                ApprenticeshipHashedId = viewModel.ApprenticeshipHashedId
            });
    }

    [Route("{apprenticeshipHashedId}/approvals/confirmed")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [HttpGet]
    public IActionResult ApprenticeshipApprovalRequestConfirmed(BaseApprenticeshipApprovalRequest request)
    {
        var name = TempData[ApprenticeshipApprovalConfirmedNameTempDataKey] as string;
        return View(new ApprenticeshipApprovalRequestViewModel
        {
            AccountHashedId = request.AccountHashedId,
            ApprenticeshipHashedId = request.ApprenticeshipHashedId,
            Name = name
        });
    }

    [Route("{apprenticeshipHashedId}/view-alerts")]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [HttpGet]
    public async Task<IActionResult> ViewApprovalRequestAlerts(ApprenticeshipApprovalRequestAlertsRequest request)
    {
        var viewModel = await modelMapper.Map<ApprenticeshipApprovalRequestAlertsViewModel>(request);
        return View(viewModel);
    }

    [HttpPost]
    [Authorize(Policy = nameof(PolicyNames.AccessApprenticeship))]
    [Route("{apprenticeshipHashedId}/view-alerts")]
    public async Task<IActionResult> ViewApprovalRequestAlerts(
       ApprenticeshipApprovalRequestAlertsViewModel viewModel)
    {
        var request = await modelMapper.Map<UpdateApprovalRequestAlertAcknowledgeRequest>(viewModel);

        await outerApi.UpdateApprovalRequestAlertAcknowledge(viewModel.AccountId, viewModel.ApprenticeshipId, request);
        return RedirectToAction(nameof(ApprenticeshipDetails),
                    new ApprenticeshipDetailsRequest
                    {
                        AccountHashedId = viewModel.AccountHashedId,
                        ApprenticeshipHashedId = viewModel.ApprenticeshipHashedId
                    });
    }

    private async Task<Guid> StoreEditApprenticeshipRequestViewModelInCache(EditApprenticeshipRequestViewModel model, Guid? key)
    {
        key ??= Guid.NewGuid();
        await cacheStorageService.SaveToCache(key.Value, model, 1);

        return key.Value;
    }

    private async Task<EditApprenticeshipRequestViewModel> GetStoredEditApprenticeshipRequestViewModelFromCache(Guid? key)
    {
        if (key.IsNotNullOrEmpty())
        {
            return await cacheStorageService.RetrieveFromCache<EditApprenticeshipRequestViewModel>(key.Value);
        }

        return null;
    }

    private async Task DeleteEditApprenticeshipRequestViewModelInCache(Guid? key)
    {
        if (key.IsNotNullOrEmpty())
        {
            await cacheStorageService.DeleteFromCache(key.Value);
        }
    }
}