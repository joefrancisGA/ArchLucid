using System.Text.Json;

using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Drafts;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Manifest;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class ArchitectureSealDeltaComparerTests
{
    [Fact]
    public void Compare_ignores_inferred_entries_without_a_key_on_either_side()
    {
        TransparencyTrail storedTrail = JsonSerializer.Deserialize<TransparencyTrail>(
            """{"inferred":[{},{"key":"scale","value":"before","confidence":80}]}""")!;
        TransparencyTrail draftTrail = JsonSerializer.Deserialize<TransparencyTrail>(
            """{"inferred":[{"key":null},{"key":"scale","value":"after","confidence":80}]}""")!;

        List<ArchitectureSealDeltaItem> diffs = ArchitectureSealDeltaComparer.Compare(
            new ManifestDocument { FeasibilityVerdict = new FeasibilityVerdict { TransparencyTrail = storedTrail } },
            new DraftRequestDocument { TransparencyTrail = draftTrail },
            new ArchitectureRequest { Assumptions = [] });

        ArchitectureSealDeltaItem change = diffs.Should().ContainSingle().Subject;
        change.Section.Should().Be("Inferred");
        change.Key.Should().Be("scale");
        change.BeforeValue.Should().Be("before (confidence 80)");
        change.AfterValue.Should().Be("after (confidence 80)");
    }

    [Fact]
    public void Compare_does_not_emit_trail_removals_when_draft_trail_was_never_populated()
    {
        ManifestDocument sealedManifest = new()
        {
            FeasibilityVerdict = new FeasibilityVerdict
            {
                TransparencyTrail = new TransparencyTrail
                {
                    Asserted = [new AssertedTrailEntry { Key = "cloudTarget", Value = "Azure" }],
                },
            },
        };

        DraftRequestDocument draftDocument = new()
        {
            TransparencyTrail = new TransparencyTrail(),
        };

        ArchitectureRequest projectedDraft = new() { Assumptions = [] };

        List<ArchitectureSealDeltaItem> diffs = ArchitectureSealDeltaComparer.Compare(
            sealedManifest,
            draftDocument,
            projectedDraft);

        diffs.Should().NotContain(item => item.Section == "Asserted" || item.Section == "Inferred");
    }

    [Fact]
    public void Compare_ignores_case_only_assumption_changes_but_keeps_real_additions_and_removals()
    {
        List<ArchitectureSealDeltaItem> diffs = ArchitectureSealDeltaComparer.Compare(
            new ManifestDocument { Assumptions = ["Use the shared catalog", "Old billing queue"] },
            new DraftRequestDocument(),
            new ArchitectureRequest { Assumptions = ["USE THE SHARED CATALOG", "New billing queue"] });

        diffs.Should().HaveCount(2);
        diffs.Should().ContainSingle(item => item.Section == "Assumptions"
            && item.DiffKind == "Removed" && item.BeforeValue == "Old billing queue");
        diffs.Should().ContainSingle(item => item.Section == "Assumptions"
            && item.DiffKind == "Added" && item.AfterValue == "New billing queue");
    }
}
