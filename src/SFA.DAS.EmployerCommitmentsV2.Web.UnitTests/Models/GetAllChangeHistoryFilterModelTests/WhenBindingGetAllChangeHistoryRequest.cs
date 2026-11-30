using FluentAssertions;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;

namespace SFA.DAS.EmployerCommitmentsV2.Web.UnitTests.Models.GetAllChangeHistoryFilterModelTests;

public class WhenBindingGetAllChangeHistoryRequest
{
    [Test]
    public void ThenPageNumberDefaultsToOne()
    {
        new GetAllChangeHistoryRequest().PageNumber.Should().Be(1);
    }

    [TestCase(0, 1)]
    [TestCase(-5, 1)]
    [TestCase(3, 3)]
    public void ThenPageNumberIsClampedToOne(int value, int expected)
    {
        var request = new GetAllChangeHistoryRequest { PageNumber = value };

        request.PageNumber.Should().Be(expected);
    }
}