using System.Reflection;

using ArchLucid.Core.Diagnostics;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Diagnostics;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class DiagnosticEventNamesTests
{
    [Fact]
    public void All_constants_are_non_empty_lowercase_dot_separated()
    {
        IEnumerable<string> values = typeof(DiagnosticEventNames)
            .GetNestedTypes(BindingFlags.Public | BindingFlags.Static)
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
            .Where(f => f is { IsLiteral: true, IsInitOnly: false } && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!);

        values.Should().NotBeEmpty();

        foreach (string value in values)
        {
            value.Should().NotBeNullOrWhiteSpace();
            value.Should().MatchRegex("^[a-z0-9]+(?:\\.[a-z0-9]+)+$");
        }
    }

    [Fact]
    public void Documented_export_success_and_evidence_failure_event_names_are_stable()
    {
        DiagnosticEventNames.Export.Succeeded.Should().Be("export.succeeded");
        DiagnosticEventNames.Evidence.IngestFailed.Should().Be("evidence.ingest.failed");
    }
}
