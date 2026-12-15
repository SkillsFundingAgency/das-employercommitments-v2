using FluentAssertions;
using Microsoft.AspNetCore.Html;
using SFA.DAS.EmployerCommitmentsV2.Enums;
using SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Responses;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;

namespace SFA.DAS.EmployerCommitmentsV2.Web.UnitTests.Models.GetAllChangeHistoryFilterModelTests;

public class WhenUsingGetAllChangeHistoryFilterModel
{
    [Test]
    public void AndNoFilters_ThenSearchOrFiltersAppliedIsFalseAndMessageEmpty()
    {
        var model = new GetAllChangeHistoryFilterModel();

        model.SearchOrFiltersApplied.Should().BeFalse();
        model.GetUsedFilters().Should().BeEmpty();
        model.FiltersUsedMessage.Should().Be(HtmlString.Empty);
    }

    [TestCase("term", null, null)]
    [TestCase(null, 10000001L, null)]
    [TestCase(null, null, LearningChangeType.ManualUpdate)]
    public void AndAnyFilterSet_ThenSearchOrFiltersAppliedIsTrue(string searchTerm, long? providerUkprn, LearningChangeType? decision)
    {
        var model = new GetAllChangeHistoryFilterModel
        {
            SearchTerm = searchTerm,
            SelectedProviderUkprn = providerUkprn,
            SelectedDecision = decision
        };

        model.SearchOrFiltersApplied.Should().BeTrue();
    }

    [Test]
    public void AndAllFiltersSet_ThenMessageListsAllFilters()
    {
        var model = new GetAllChangeHistoryFilterModel
        {
            SearchTerm = "smith",
            SelectedProviderUkprn = 10000001,
            ProviderFilters = [new ChangeHistoryProvider { Ukprn = 10000001, Name = "Provider A" }],
            SelectedDecision = LearningChangeType.EmployerApproved
        };

        model.FiltersUsedMessage.Value.Should()
            .Be("matching <strong>‘smith’</strong>, <strong>Provider A</strong> and <strong>Approved</strong>");
    }

    [Test]
    public void AndFiltersContainHtml_ThenValuesAreEncoded()
    {
        var model = new GetAllChangeHistoryFilterModel
        {
            SearchTerm = "<b>",
            SelectedProviderUkprn = 10000001,
            ProviderFilters = [new ChangeHistoryProvider { Ukprn = 10000001, Name = "<i>" }]
        };

        model.GetUsedFilters().Should().Equal("‘&lt;b&gt;’", "&lt;i&gt;");
    }

    [TestCase(0, 50, 0, false)]
    [TestCase(50, 50, 1, false)]
    [TestCase(51, 50, 2, true)]
    [TestCase(200, 50, 4, true)]
    public void ThenTotalPagesIsCalculatedFromTotalCount(int totalCount, int pageSize, int expectedPages, bool expectedShowLinks)
    {
        var model = new GetAllChangeHistoryFilterModel { TotalCount = totalCount, PageSize = pageSize };

        model.TotalPages.Should().Be(expectedPages);
        model.ShowPageLinks.Should().Be(expectedShowLinks);
    }

    [TestCase(1, 50, 120, 1, 50)]
    [TestCase(2, 50, 120, 51, 100)]
    [TestCase(3, 50, 120, 101, 120)]
    [TestCase(1, 50, 0, 0, 0)]
    public void ThenPagedRecordsFromAndToAreCorrect(int pageNumber, int pageSize, int totalCount, int expectedFrom, int expectedTo)
    {
        var model = new GetAllChangeHistoryFilterModel { PageNumber = pageNumber, PageSize = pageSize, TotalCount = totalCount };

        model.PagedRecordsFrom.Should().Be(expectedFrom);
        model.PagedRecordsTo.Should().Be(expectedTo);
    }

    [Test]
    public void ThenRouteDataContainsAccountAndAppliedFiltersOnly()
    {
        var model = new GetAllChangeHistoryFilterModel
        {
            AccountHashedId = "ABC123",
            SelectedProviderUkprn = 10000001,
            SelectedDecision = LearningChangeType.EmployerRejected,
            PageSize = 50
        };

        model.RouteData.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            { "AccountHashedId", "ABC123" },
            { "SelectedProviderUkprn", "10000001" },
            { "SelectedDecision", "EmployerRejected" },
            { "PageSize", "50" }
        });
    }

    [Test]
    public void ThenPageLinksPreserveFiltersAndSort()
    {
        var model = new GetAllChangeHistoryFilterModel
        {
            AccountHashedId = "ABC123",
            SearchTerm = "smith",
            SelectedProviderUkprn = 10000001,
            SelectedDecision = LearningChangeType.EmployerRejected,
            SortField = "AppliedDate",
            ReverseSort = true,
            PageNumber = 2,
            PageSize = 50,
            TotalCount = 200
        };

        var links = model.PageLinks.ToList();

        links.Should().NotBeEmpty();
        foreach (var link in links)
        {
            link.RouteData["AccountHashedId"].Should().Be("ABC123");
            link.RouteData["SearchTerm"].Should().Be("smith");
            link.RouteData["SelectedProviderUkprn"].Should().Be("10000001");
            link.RouteData.Should().NotContainKey("SelectedProvider");
            link.RouteData["SelectedDecision"].Should().Be("EmployerRejected");
            link.RouteData["PageSize"].Should().Be("50");
            link.RouteData["SortField"].Should().Be("AppliedDate");
            link.RouteData["ReverseSort"].Should().Be("True");
            link.RouteData.Should().ContainKey("PageNumber");
        }

        links.Single(l => l.IsCurrent == true).Label.Should().Be("2");
        links.First().Label.Should().Be("Previous");
        links.Last().Label.Should().Be("Next");
    }

    [Test]
    public void AndNoSortField_ThenPageLinksDoNotContainSort()
    {
        var model = new GetAllChangeHistoryFilterModel { PageNumber = 1, PageSize = 50, TotalCount = 120 };

        model.PageLinks.Should().OnlyContain(l => !l.RouteData.ContainsKey("SortField") && !l.RouteData.ContainsKey("ReverseSort"));
    }

    [Test]
    public void AndSinglePage_ThenNoPrevOrNextLinks()
    {
        var model = new GetAllChangeHistoryFilterModel { PageNumber = 1, PageSize = 50, TotalCount = 10 };

        model.PageLinks.Should().NotContain(l => l.Label == "Previous" || l.Label == "Next");
    }

    [TestCase(0, 0, true, false)]
    [TestCase(10, 0, false, true)]
    [TestCase(10, 5, false, false)]
    public void ThenEmptyStatesAreCorrect(int totalChangeHistory, int totalCount, bool expectedNoHistory, bool expectedNoFilteredResults)
    {
        var model = new GetAllChangeHistoryFilterModel { TotalChangeHistory = totalChangeHistory, TotalCount = totalCount };

        model.HasNoChangeHistory.Should().Be(expectedNoHistory);
        model.HasNoFilteredResults.Should().Be(expectedNoFilteredResults);
    }

    [TestCase(null, false, "ProviderName", "False")]
    [TestCase("AppliedDate", false, "ProviderName", "False")]
    [TestCase("ProviderName", false, "ProviderName", "True")]
    [TestCase("providername", false, "ProviderName", "True")]
    [TestCase("ProviderName", true, "ProviderName", "False")]
    [TestCase(null, false, "AppliedDate", "False")]
    [TestCase("LearnerName", false, "AppliedDate", "False")]
    [TestCase("AppliedDate", false, "AppliedDate", "True")]
    [TestCase("AppliedDate", true, "AppliedDate", "False")]
    public void ThenSortRouteDataTogglesReverseSortForSameField(string currentSort, bool currentReverse, string newSort, string expectedReverse)
    {
        var model = new GetAllChangeHistoryFilterModel
        {
            AccountHashedId = "ABC123",
            SearchTerm = "smith",
            SelectedProviderUkprn = 10000001,
            SortField = currentSort,
            ReverseSort = currentReverse
        };

        var routeData = model.BuildSortRouteData(newSort);

        routeData["SortField"].Should().Be(newSort);
        routeData["ReverseSort"].Should().Be(expectedReverse);
        routeData["SearchTerm"].Should().Be("smith");
        routeData["SelectedProviderUkprn"].Should().Be("10000001");
        routeData["AccountHashedId"].Should().Be("ABC123");
        routeData.Should().NotContainKey("PageNumber");
    }

    [Test]
    public void AndSelectedUkprnNotInProviders_ThenSelectedProviderNameIsNull()
    {
        var model = new GetAllChangeHistoryFilterModel
        {
            SelectedProviderUkprn = 99,
            ProviderFilters = [new ChangeHistoryProvider { Ukprn = 1, Name = "Provider A" }]
        };

        model.SelectedProviderName.Should().BeNull();
    }

    [TestCase("AppliedDate", false, "AppliedDate", "ascending")]
    [TestCase("applieddate", false, "AppliedDate", "ascending")]
    [TestCase("AppliedDate", true, "AppliedDate", "descending")]
    [TestCase("AppliedDate", false, "LearnerName", null)]
    [TestCase(null, false, "AppliedDate", null)]
    public void ThenAriaSortIsSetOnlyOnActiveColumnIgnoringCase(string sortField, bool reverseSort, string column, string expected)
    {
        var viewModel = new GetAllChangeHistoryListViewModel
        {
            FilterModel = new GetAllChangeHistoryFilterModel { SortField = sortField, ReverseSort = reverseSort }
        };

        viewModel.GetAriaSort(column).Should().Be(expected);
    }

    [TestCase("applieddate", true, "das-table__sort das-table__sort--desc")]
    [TestCase("LEARNERNAME", false, "das-table__sort")]
    public void ThenSortHeaderClassMatchesActiveColumnIgnoringCase(string sortField, bool reverseSort, string expectedAppliedDateClass)
    {
        var viewModel = new GetAllChangeHistoryListViewModel
        {
            FilterModel = new GetAllChangeHistoryFilterModel { SortField = sortField, ReverseSort = reverseSort }
        };

        viewModel.GetSortHeaderClass("AppliedDate").Should().Be(expectedAppliedDateClass);
    }

    [TestCase("LearnerName", false, "ascending", "A to Z")]
    [TestCase("ProviderName", true, "descending", "Z to A")]
    [TestCase("AppliedDate", false, "ascending", "oldest first")]
    [TestCase("applieddate", true, "descending", "newest first")]
    public void ThenAriaSortHelpDescribesCurrentDirection(string sortField, bool reverseSort, string expected, string expectedHelp)
    {
        var viewModel = new GetAllChangeHistoryListViewModel
        {
            FilterModel = new GetAllChangeHistoryFilterModel { SortField = sortField, ReverseSort = reverseSort }
        };

        viewModel.AriaSortValue.Should().Be(expected);
        viewModel.AriaSortHelp.Should().Be(expectedHelp);
    }
}
