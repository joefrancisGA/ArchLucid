using ArchLucid.Decisioning.Findings;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests.Findings;

[Trait("Suite", "Decisioning")]
public sealed class PolicyPackToggleCompareMarkdownTests
{
    [Fact]
    public void Build_null_snapshot_throws()
    {
        Action act = () => PolicyPackToggleCompareMarkdown.Build(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Build_empty_snapshot_matches_golden_header_and_table_shell()
    {
        string markdown = PolicyPackToggleCompareMarkdown.Build(new PolicyPackToggleCompareSnapshot
        {
            FilteredRuleKeyRows = [],
            BundledP1Rows = [],
        });

        markdown.Should().Be(
            """
            # Policy pack toggle compare

            > **Scope:** Checked-in regression artifact for declaration-security pack toggle; internal QA only — not buyer-facing certification evidence.

            claimBoundary: proves tenant rule keys and bundled P1 SOC 2 vs CIS Azure packs change **declaration-security-baseline** findings on a fixed graph. Coverage, topology, cost, and inventory engines remain pack-inert; not evidence that all engines are policy-aware.

            **Graph:** one `TopologyResource` (`api`) with `tf.public_network_access=enabled` and `httpsOnly=false`.

            **Guard:** `PolicyPackToggleCompareReportTests` (`ArchLucid.Decisioning.Tests`, `Suite=Core`). Regenerate with `ARCHLUCID_RECORD_POLICY_PACK_TOGGLE_COMPARE=1`.

            ## Filtered rule-key postures (`PolicyFilteredDeclarationGoldenCorpusTests`)

            | Posture | Filtered rule id | Finding title | PolicyRuleId |
            | --- | --- | --- | --- |

            ## Bundled P1 packs (`PolicyPackP1ToggleGoldenCorpusTests`)

            | Posture | Pack content file | Priority floor | Finding title | PolicyRuleId |
            | --- | --- | --- | --- | --- |


            """);
    }

    [Fact]
    public void Build_bundled_rows_preserve_the_priority_floor_column_even_when_empty()
    {
        string markdown = PolicyPackToggleCompareMarkdown.Build(new PolicyPackToggleCompareSnapshot
        {
            FilteredRuleKeyRows = [],
            BundledP1Rows =
            [
                new()
                {
                    Posture = "Fixed floor",
                    PackOrRuleKey = "cost-pack.json",
                    PriorityFloor = "80",
                    FindingTitle = "Cost ceiling missing",
                    PolicyRuleId = "cost-001",
                },
                new()
                {
                    Posture = "No floor",
                    PackOrRuleKey = "capacity-pack.json",
                    FindingTitle = "Capacity target missing",
                    PolicyRuleId = "capacity-001",
                },
            ],
        });

        string[] lines = markdown.Split('\n');
        lines.Should().ContainInOrder(
            "| Posture | Pack content file | Priority floor | Finding title | PolicyRuleId |",
            "| Fixed floor | cost-pack.json | 80 | Cost ceiling missing | cost-001 |",
            "| No floor | capacity-pack.json |  | Capacity target missing | capacity-001 |");
    }

    [Fact]
    public void Build_escapes_pipe_characters_in_table_cells()
    {
        string markdown = PolicyPackToggleCompareMarkdown.Build(new PolicyPackToggleCompareSnapshot
        {
            FilteredRuleKeyRows =
            [
                new PolicyPackToggleCompareFindingRow
                {
                    Posture = "A|B",
                    PackOrRuleKey = "soc2-004",
                    FindingTitle = "title|fragment",
                    PolicyRuleId = "soc2-004",
                },
            ],
            BundledP1Rows = [],
        });

        markdown.Should().Contain("| A\\|B | soc2-004 | title\\|fragment | soc2-004 |");
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("\r")]
    public void Build_keeps_multiline_cell_values_on_a_single_table_row(string lineEnding)
    {
        string markdown = PolicyPackToggleCompareMarkdown.Build(new PolicyPackToggleCompareSnapshot
        {
            FilteredRuleKeyRows = [],
            BundledP1Rows =
            [
                new()
                {
                    Posture = "SOC 2",
                    PackOrRuleKey = "soc2.json",
                    PriorityFloor = "80",
                    FindingTitle = $"first{lineEnding}second|segment",
                    PolicyRuleId = "soc2-004",
                },
            ],
        });

        markdown.Split('\n').Should().Contain("| SOC 2 | soc2.json | 80 | first second\\|segment | soc2-004 |");
    }
}
