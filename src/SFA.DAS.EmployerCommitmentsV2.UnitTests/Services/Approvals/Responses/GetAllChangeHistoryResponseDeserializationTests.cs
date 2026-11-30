using System;
using FluentAssertions;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using NUnit.Framework;
using SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Responses;

namespace SFA.DAS.EmployerCommitmentsV2.UnitTests.Services.Approvals.Responses;

public class GetAllChangeHistoryResponseDeserializationTests
{
    [Test]
    public void Deserialize_ThenMapsAllApiContractFields()
    {
        const string json = """
            {
              "changeHistory": [ {}, {} ],
              "totalNumberOfRecords": 200,
              "totalChangeHistory": 456,
              "pageNumber": 2,
              "availableFrom": "2026-03-15T10:22:00",
              "changeHistoryFiltersValue": {
                "providerNames": [ "Provider A", "Provider B" ]
              }
            }
            """;

        var result = JsonConvert.DeserializeObject<GetAllChangeHistoryResponse>(json,
            new JsonSerializerSettings { ContractResolver = new CamelCasePropertyNamesContractResolver() });

        result.ChangeHistory.Should().HaveCount(2);
        result.TotalNumberOfRecords.Should().Be(200);
        result.TotalChangeHistory.Should().Be(456);
        result.PageNumber.Should().Be(2);
        result.AvailableFrom.Should().Be(new DateTime(2026, 3, 15, 10, 22, 0));
        result.ChangeHistoryFiltersValue.ProviderNames.Should().Equal("Provider A", "Provider B");
    }
}
