using FluentAssertions;

namespace ArchLucid.Architecture.Tests;

[Trait("Category", "Architecture")]
[Trait("Suite", "Core")]
public sealed class DecisioningCompatibilityStubAmbiguousOrchestratorReferenceGuardRegressionTests
{
    [Fact]
    public void Negative_bare_port_import_without_alias_is_a_violation()
    {
        const string source = """
            using ArchLucid.Core.Persistence.Ports;

            public sealed class Fixture
            {
                public void M(IFindingsOrchestrator o) { }
            }
            """;

        IReadOnlyList<DecisioningCompatibilityStubAmbiguousOrchestratorReferenceScanner.Violation> violations =
            ScanSnippet(source);

        violations.Should().ContainSingle()
            .Which.Snippet.Should().Contain("IFindingsOrchestrator");
    }

    [Fact]
    public void Positive_canonical_alias_import_is_allowed()
    {
        const string source = """
            using IFindingsOrchestrator = ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator;

            public sealed class Fixture
            {
                public void M(IFindingsOrchestrator o) { }
            }
            """;

        ScanSnippet(source).Should().BeEmpty();
    }

    [Fact]
    public void Positive_fully_qualified_reference_without_namespace_import_is_allowed()
    {
        const string source = """
            public sealed class Fixture
            {
                public void M(ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator o) { }
            }
            """;

        ScanSnippet(source).Should().BeEmpty();
    }

    private static IReadOnlyList<DecisioningCompatibilityStubAmbiguousOrchestratorReferenceScanner.Violation> ScanSnippet(
        string source)
    {
        string root = Path.Combine(Path.GetTempPath(), "al-ambiguous-orchestrator-" + Guid.NewGuid().ToString("N"));
        string apiTests = Path.Combine(root, "ArchLucid.Api.Tests");
        Directory.CreateDirectory(apiTests);
        File.WriteAllText(Path.Combine(apiTests, "Snippet.cs"), source);

        try
        {
            return DecisioningCompatibilityStubAmbiguousOrchestratorReferenceScanner.ScanApiTestsProject(root);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}