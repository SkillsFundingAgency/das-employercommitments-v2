using FluentAssertions;
using NUnit.Framework;
using SFA.DAS.EmployerCommitmentsV2.Enums;
using SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Requests;

namespace SFA.DAS.EmployerCommitmentsV2.UnitTests.Services.Approvals.Requests;

public class GetAllChangeHistoryRequestTests
{
    [Test]
    public void AndNoOptionalValues_ThenUrlHasNoQueryString()
    {
        var request = new GetAllChangeHistoryRequest(123, 0, 0, null, false, null, null, null);

        request.GetUrl.Should().Be("employer/123/apprentices/change-history");
    }

    [Test]
    public void AndAllValuesSet_ThenUrlContainsAllQueryParameters()
    {
        var request = new GetAllChangeHistoryRequest(123, 2, 50, "AppliedDate", true, "smith", "Provider A", LearningChangeType.EmployerRejected);

        var url = request.GetUrl;

        url.Should().StartWith("employer/123/apprentices/change-history?");
        url.Should().Contain("pageNumber=2");
        url.Should().Contain("pageItemCount=50");
        url.Should().Contain("sortField=AppliedDate");
        url.Should().Contain("reverseSort=true");
        url.Should().Contain("searchTerm=smith");
        url.Should().Contain("selectedProvider=Provider%20A");
        url.Should().Contain("selectedDecision=EmployerRejected");
    }

    [Test]
    public void AndReverseSortIsFalse_ThenReverseSortIsNotSent()
    {
        var request = new GetAllChangeHistoryRequest(123, 1, 50, "AppliedDate", false, null, null, null);

        request.GetUrl.Should().NotContain("reverseSort");
    }

    [Test]
    public void AndValuesNeedEncoding_ThenTheyAreEncodedAndSearchIsTrimmed()
    {
        var request = new GetAllChangeHistoryRequest(123, 1, 50, null, false, "  O'Neil & Co  ", "A&B Training", null);

        var url = request.GetUrl;

        url.Should().Contain("searchTerm=O%27Neil%20%26%20Co");
        url.Should().Contain("selectedProvider=A%26B%20Training");
    }

    [Test]
    public void AndOptionalValuesAreEmptyOrWhitespace_ThenTheyAreLeftOut()
    {
        var request = new GetAllChangeHistoryRequest(123, 1, 50, "", false, "   ", "", null);

        var url = request.GetUrl;

        url.Should().NotContain("searchTerm");
        url.Should().NotContain("selectedProvider");
        url.Should().NotContain("sortField");
        url.Should().NotContain("selectedDecision");
        url.Should().Contain("pageNumber=1").And.Contain("pageItemCount=50");
    }
}
