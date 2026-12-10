using System.Text.Json;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class ArchitectureSealDeltaResponseDeserializationTests
{
    private static readonly Guid ArchitectureId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static readonly Guid LatestSealedManifestId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private static readonly Guid CurrentDraftId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    private const string PopulatedJson = """
        {
          "architectureId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
          "hasPriorSeal": true,
          "latestSealedManifestId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
          "currentDraftId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
          "diffs": [
            {
              "section": "assumptions",
              "key": "region",
              "diffKind": "changed",
              "beforeValue": "eastus",
              "afterValue": "westus",
              "notes": "draft moved region"
            }
          ],
          "honestyCopy": "Orientation only.",
          "emptyStateCopy": null
        }
        """;

    [Fact]
    public void Deserialize_null_diffs_yields_empty_list_not_null()
    {
        const string json = """
            {
              "diffs": null
            }
            """;

        ArchitectureSealDeltaResponse? result =
            JsonSerializer.Deserialize<ArchitectureSealDeltaResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Diffs.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_uses_honesty_default_and_empty_diffs()
    {
        const string json = "{}";

        ArchitectureSealDeltaResponse? result =
            JsonSerializer.Deserialize<ArchitectureSealDeltaResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ArchitectureId.Should().Be(Guid.Empty);
        result.HasPriorSeal.Should().BeFalse();
        result.LatestSealedManifestId.Should().BeNull();
        result.LatestSealedReviewRunId.Should().BeNull();
        result.CurrentDraftId.Should().BeNull();
        result.Diffs.Should().NotBeNull().And.BeEmpty();
        result.HonestyCopy.Should().Be(ArchitectureSealDeltaHonesty.OrientationOnly);
        result.EmptyStateCopy.Should().BeNull();
    }

    [Fact]
    public void Deserialize_preserves_seal_identity_and_diff_row()
    {
        ArchitectureSealDeltaResponse? result =
            JsonSerializer.Deserialize<ArchitectureSealDeltaResponse>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ArchitectureId.Should().Be(ArchitectureId);
        result.HasPriorSeal.Should().BeTrue();
        result.LatestSealedManifestId.Should().Be(LatestSealedManifestId);
        result.LatestSealedReviewRunId.Should().BeNull();
        result.CurrentDraftId.Should().Be(CurrentDraftId);
        result.HonestyCopy.Should().Be("Orientation only.");
        result.EmptyStateCopy.Should().BeNull();
        result.Diffs.Should().ContainSingle();
        ArchitectureSealDeltaItem diff = result.Diffs[0];
        diff.Section.Should().Be("assumptions");
        diff.Key.Should().Be("region");
        diff.DiffKind.Should().Be("changed");
        diff.BeforeValue.Should().Be("eastus");
        diff.AfterValue.Should().Be("westus");
        diff.Notes.Should().Be("draft moved region");
    }

    [Fact]
    public void Deserialize_round_trips_seal_identity_and_diff_row()
    {
        ArchitectureSealDeltaResponse? result =
            JsonSerializer.Deserialize<ArchitectureSealDeltaResponse>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        ArchitectureSealDeltaResponse? restored =
            JsonSerializer.Deserialize<ArchitectureSealDeltaResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.ArchitectureId.Should().Be(result!.ArchitectureId);
        restored.HasPriorSeal.Should().Be(result.HasPriorSeal);
        restored.LatestSealedManifestId.Should().Be(result.LatestSealedManifestId);
        restored.CurrentDraftId.Should().Be(result.CurrentDraftId);
        restored.HonestyCopy.Should().Be(result.HonestyCopy);
        restored.EmptyStateCopy.Should().BeNull();
        restored.Diffs.Should().ContainSingle();
        restored.Diffs[0].Section.Should().Be(result.Diffs[0].Section);
        restored.Diffs[0].Key.Should().Be(result.Diffs[0].Key);
        restored.Diffs[0].DiffKind.Should().Be(result.Diffs[0].DiffKind);
        restored.Diffs[0].BeforeValue.Should().Be(result.Diffs[0].BeforeValue);
        restored.Diffs[0].AfterValue.Should().Be(result.Diffs[0].AfterValue);
        restored.Diffs[0].Notes.Should().Be(result.Diffs[0].Notes);
    }
}
