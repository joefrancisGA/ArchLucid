using System.Text;

using ArchLucid.Core.TechnologyLedger;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Persistence.TechnologyLedger;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Orchestration;

[Trait("Suite", "Core")]
public sealed class TechnologyLedgerPromptFormatterTests
{
    [Fact]
    public void FormatTechnologyLedgerContext_returns_empty_when_no_entries()
    {
        TechnologyLedgerPromptFormatter.FormatTechnologyLedgerContext([]).Should().BeEmpty();
    }

    [Fact]
    public void FormatTechnologyLedgerContext_returns_formatted_block_when_entries_exist()
    {
        DateTime utc = DateTime.SpecifyKind(new DateTime(2026, 1, 1, 0, 0, 0), DateTimeKind.Utc);
        List<TechnologyLedgerEntry> entries =
        [
            CreateEntry(TechnologyLedgerRole.CloudPlatform, "Microsoft Azure", TechnologyLedgerStatus.Chosen, utc),
        ];

        string text = TechnologyLedgerPromptFormatter.FormatTechnologyLedgerContext(entries);

        text.Should().Contain("Technology Ledger (canonical baseline for this run):");
        text.Should().Contain("CloudPlatform");
    }

    [Fact]
    public void AppendTechnologyLedgerContext_sorts_by_role_then_created_utc()
    {
        DateTime earlier = DateTime.SpecifyKind(new DateTime(2026, 1, 1, 0, 0, 0), DateTimeKind.Utc);
        DateTime later = DateTime.SpecifyKind(new DateTime(2026, 1, 2, 0, 0, 0), DateTimeKind.Utc);
        List<TechnologyLedgerEntry> entries =
        [
            CreateEntry(TechnologyLedgerRole.Region, "eastus", TechnologyLedgerStatus.Chosen, later),
            CreateEntry(TechnologyLedgerRole.CloudPlatform, "Microsoft Azure", TechnologyLedgerStatus.Chosen, earlier),
        ];

        StringBuilder sb = new();
        TechnologyLedgerPromptFormatter.AppendTechnologyLedgerContext(sb, entries);
        string text = sb.ToString();

        int cloudIndex = text.IndexOf("CloudPlatform", StringComparison.Ordinal);
        int regionIndex = text.IndexOf("Region", StringComparison.Ordinal);
        cloudIndex.Should().BeLessThan(regionIndex);
        text.Should().Contain("Chosen");
    }

    [Fact]
    public void AppendTechnologyLedgerContext_truncates_after_thirty_two_entries()
    {
        DateTime utc = DateTime.SpecifyKind(new DateTime(2026, 1, 1, 0, 0, 0), DateTimeKind.Utc);
        List<TechnologyLedgerEntry> entries = Enumerable.Range(0, 40)
            .Select(index => CreateEntry(TechnologyLedgerRole.Other, $"tech-{index}", TechnologyLedgerStatus.Assumed, utc))
            .ToList();

        StringBuilder sb = new();
        TechnologyLedgerPromptFormatter.AppendTechnologyLedgerContext(sb, entries);
        string text = sb.ToString();

        text.Should().Contain("truncated");
        text.Should().Contain("32 of 40");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Prompt_cap_keeps_chosen_entries_before_filling_non_authoritative_slots(bool stagedSummary)
    {
        DateTime utc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        List<TechnologyLedgerEntry> entries = Enumerable.Range(0, 40)
            .Select(index => CreateEntry(TechnologyLedgerRole.ComputeRuntime, $"assumed-{index:D2}",
                TechnologyLedgerStatus.Assumed, utc.AddMinutes(index)))
            .ToList();
        entries.Add(CreateEntry(TechnologyLedgerRole.Other, "Approved component", TechnologyLedgerStatus.Chosen, utc));

        StringBuilder builder = new();
        if (stagedSummary)
            TechnologyLedgerPromptFormatter.AppendLedgerEntryLines(builder, entries);
        else
            TechnologyLedgerPromptFormatter.AppendTechnologyLedgerContext(builder, entries);

        string rendered = builder.ToString();
        rendered.Should().Contain("Other: Approved component");
        rendered.Should().Contain("assumed-30").And.NotContain("assumed-31");
        rendered.Should().Contain("32 of 41");
        rendered.Split('\n').Count(line => line.StartsWith("- ", StringComparison.Ordinal)).Should().Be(32);
        rendered.IndexOf("assumed-30", StringComparison.Ordinal).Should()
            .BeLessThan(rendered.IndexOf("Approved component", StringComparison.Ordinal));
    }

    private static TechnologyLedgerEntry CreateEntry(
        TechnologyLedgerRole role,
        string technologyName,
        TechnologyLedgerStatus status,
        DateTime createdUtc) =>
        new()
        {
            RunId = "run-1",
            Role = role,
            TechnologyName = technologyName,
            ProviderFamily = CloudProvider.Azure,
            Status = status,
            Source = TechnologyLedgerSource.User,
            CreatedUtc = createdUtc,
            UpdatedUtc = createdUtc,
        };

    [Fact]
    public void AppendLedgerEntryLines_orders_equal_roles_by_creation_time_even_when_input_is_reversed()
    {
        DateTime earlier = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        DateTime later = earlier.AddMinutes(5);
        List<TechnologyLedgerEntry> entries =
        [
            CreateEntry(TechnologyLedgerRole.ComputeRuntime, "Second reviewed runtime", TechnologyLedgerStatus.Chosen, later),
            CreateEntry(TechnologyLedgerRole.ComputeRuntime, "First reviewed runtime", TechnologyLedgerStatus.Chosen, earlier),
        ];
        StringBuilder builder = new();

        TechnologyLedgerPromptFormatter.AppendLedgerEntryLines(builder, entries);

        string[] ledgerRows = builder.ToString().Split('\n')
            .Where(line => line.StartsWith("- ", StringComparison.Ordinal))
            .ToArray();
        ledgerRows.Should().HaveCount(2);
        ledgerRows[0].Should().StartWith("- ComputeRuntime: First reviewed runtime");
        ledgerRows[1].Should().StartWith("- ComputeRuntime: Second reviewed runtime");
    }
}
