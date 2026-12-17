using SFA.DAS.Employer.Shared.UI;

namespace SFA.DAS.EmployerCommitmentsV2.Web.UnitTests.Extensions;

public class UrlBuilderRouteTests
{
    private const string AccountsBaseUrl = "https://accounts.test-eas.apprenticeships.education.gov.uk";

    private UrlBuilder _sut;

    [SetUp]
    public void Arrange()
    {
        _sut = new UrlBuilder("test");
    }

    [Test, AutoData]
    public void AccountsAgreements_BuildsPathCorrectly(string accountHashedId)
    {
        var url = _sut.AccountsLink("AccountsAgreements", accountHashedId);

        Assert.That(url, Is.EqualTo($"{AccountsBaseUrl}/accounts/{accountHashedId}/agreements"));
    }

    [Test, AutoData]
    public void AccountsSchemes_BuildsPathCorrectly(string accountHashedId)
    {
        var url = _sut.AccountsLink("AccountsSchemes", accountHashedId);

        Assert.That(url, Is.EqualTo($"{AccountsBaseUrl}/accounts/{accountHashedId}/schemes"));
    }

    [Test, AutoData]
    public void AccountsHome_BuildsPathCorrectly(string accountHashedId)
    {
        var url = _sut.AccountsLink("AccountsHome", accountHashedId);

        Assert.That(url, Is.EqualTo($"{AccountsBaseUrl}/accounts/{accountHashedId}/teams"));
    }

    [Test, AutoData]
    public void SelectForAssign_WithAllValues_MatchesPreviousFormat(string accountHashedId, string legalEntityId, long providerId, string transferSenderId, string pledgeId, Guid sessionKey)
    {
        var url = _sut.ReservationsLink("SelectForAssign", accountHashedId, legalEntityId, providerId.ToString(), transferSenderId, pledgeId, sessionKey.ToString());

        Assert.That(url, Does.EndWith($"accounts/{accountHashedId}/reservations/{legalEntityId}/select?providerId={providerId}&transferSenderId={transferSenderId}&encodedPledgeApplicationId={pledgeId}&apprenticeshipSessionKey={sessionKey}"));
    }

    [Test, AutoData]
    public void SelectForAssign_WithNullOptionalValues_MatchesPreviousFormat(string accountHashedId, string legalEntityId, long providerId, Guid sessionKey)
    {
        var url = _sut.ReservationsLink("SelectForAssign", accountHashedId, legalEntityId, providerId.ToString(), null, null, sessionKey.ToString());

        Assert.That(url, Does.EndWith($"accounts/{accountHashedId}/reservations/{legalEntityId}/select?providerId={providerId}&transferSenderId=&encodedPledgeApplicationId=&apprenticeshipSessionKey={sessionKey}"));
    }

    [Test, AutoData]
    public void SelectBeforeProviderSelected_BuildsPathCorrectly(string accountHashedId, string legalEntityId, Guid sessionKey)
    {
        var url = _sut.ReservationsLink("SelectBeforeProviderSelected", accountHashedId, legalEntityId, sessionKey.ToString());

        Assert.That(url, Does.EndWith($"accounts/{accountHashedId}/reservations/{legalEntityId}/select?beforeProviderSelected=true&apprenticeshipSessionKey={sessionKey}"));
    }

    [Test, AutoData]
    public void SelectFromCohortDetails_WithNullOptionalValues_MatchesPreviousFormat(string accountHashedId, string legalEntityId, string cohortReference)
    {
        var url = _sut.ReservationsLink("SelectFromCohortDetails", accountHashedId, legalEntityId, cohortReference, null, null);

        Assert.That(url, Does.EndWith($"accounts/{accountHashedId}/reservations/{legalEntityId}/select?cohortReference={cohortReference}&transferSenderId=&encodedPledgeApplicationId="));
    }

    [Test, AutoData]
    public void ReservationsHome_BuildsPathCorrectly(string accountHashedId)
    {
        var url = _sut.ReservationsLink("ReservationsHome", accountHashedId);

        Assert.That(url, Does.EndWith($"accounts/{accountHashedId}/reservations"));
    }
}