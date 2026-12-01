using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Pilots;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Pilots;

[Trait("Category", "Unit")]
public sealed class PilotRoiBaselineInputsStatusResponseDeserializationTests
{
    [Theory]
    [InlineData("{}", PilotRoiBaselineInputBasis.NotCollected)]
    [InlineData("""{"reviewCycleHoursBasis":"BuyerProvided"}""", PilotRoiBaselineInputBasis.BuyerProvided)]
    public void Missing_baseline_fields_do_not_claim_buyer_provenance(
        string json, PilotRoiBaselineInputBasis expectedReviewCycle)
    {
        PilotRoiBaselineInputsStatusResponse? result =
            JsonSerializer.Deserialize<PilotRoiBaselineInputsStatusResponse>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.ReviewCycleHoursBasis.Should().Be(expectedReviewCycle);
        result.ArchitectPrepHoursPerReviewBasis.Should().Be(PilotRoiBaselineInputBasis.NotCollected);
        result.EvidenceAssemblyEffortBasis.Should().Be(PilotRoiBaselineInputBasis.NotCollected);
        result.ArchitectHourlyCostBasis.Should().Be(PilotRoiBaselineInputBasis.NotCollected);
        result.ProjectedDollarClaimsSponsorSafe.Should().BeFalse();
    }
}
