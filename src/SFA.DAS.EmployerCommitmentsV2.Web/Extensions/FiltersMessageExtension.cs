using System.Text;
using Microsoft.AspNetCore.Html;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Shared;

namespace SFA.DAS.EmployerCommitmentsV2.Web.Extensions;

public static class FiltersMessageExtension
{
    public static HtmlString GetFiltersUsedMessage(this IFilterModel model)
    {
        var filters = model.GetUsedFilters();

        if (filters.Count == 0)
        {
            return HtmlString.Empty;
        }

        var message = new StringBuilder();

        message.Append($"matching <strong>{filters[0]}</strong>");

        for (var i = 1; i < filters.Count; i++)
        {
            message.Append(i == filters.Count - 1 ? " and " : ", ");

            message.Append($"<strong>{filters[i]}</strong>");
        }

        return new HtmlString(message.ToString());
    }
}