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
}