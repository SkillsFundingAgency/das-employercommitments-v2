using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.Employer.Shared.UI;
using SFA.DAS.EmployerCommitmentsV2.Web.Extensions;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.TransferRequest;

namespace SFA.DAS.EmployerCommitmentsV2.Web.Mappers.TransferRequest;

public class TransferConfirmationWhatNextRequestMapper : IMapper<TransferConfirmationViewModel, TransferConfirmationWhatNextRequest>
{
    private readonly UrlBuilder _urlBuilder;

    public TransferConfirmationWhatNextRequestMapper(UrlBuilder urlBuilder)
    {
        _urlBuilder = urlBuilder;
    }

    public async Task<TransferConfirmationWhatNextRequest> Map(TransferConfirmationViewModel source)
    {
        return await Task.FromResult(new TransferConfirmationWhatNextRequest
        {
            WhatNextUrl = source.SelectedOption == TransferConfirmationViewModel.Option.Homepage
                ? _urlBuilder.AccountsLink("AccountsHome", source.AccountHashedId)
                : _urlBuilder.FinanceLink("TransferConnections", source.AccountHashedId)
        }); ;
    }
}