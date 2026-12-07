using FluentAssertions;

namespace ArchLucid.Architecture.Tests;

[Trait("Category", "Architecture")]
[Trait("Suite", "Core")]
public sealed class DecisioningCompatibilityStubDiRegistrationGuardRegressionTests
{
    [Fact]
    public void Scanner_detects_legacy_findings_orchestrator_service_key_regression_from_pr_9800()
    {
        const string source = """
            using ArchLucid.Decisioning.Interfaces;
            using Microsoft.Extensions.DependencyInjection;
            using Microsoft.Extensions.DependencyInjection.Extensions;

            internal static class Fixture
            {
                internal static void Configure(IServiceCollection services, IFindingsOrchestrator mock) =>
                    services.Replace(ServiceDescriptor.Singleton<IFindingsOrchestrator>(mock));
            }
            """;

        IReadOnlyList<DecisioningCompatibilityStubDiRegistrationScanner.Violation> violations =
            DecisioningCompatibilityStubDiRegistrationScanner.ScanSource(source);

        violations.Should().ContainSingle(
            because: "replacing the legacy alias must be flagged when AuthorityPipeline consumes the canonical port");
        violations[0].ResolvedServiceType.Should().Be("ArchLucid.Decisioning.Interfaces.IFindingsOrchestrator");
    }

    [Fact]
    public void Scanner_allows_canonical_findings_orchestrator_registration_via_type_alias()
    {
        const string source = """
            using Microsoft.Extensions.DependencyInjection;
            using Microsoft.Extensions.DependencyInjection.Extensions;
            using IFindingsOrchestrator = ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator;

            internal static class Fixture
            {
                internal static void Configure(IServiceCollection services, IFindingsOrchestrator mock) =>
                    services.Replace(ServiceDescriptor.Singleton<IFindingsOrchestrator>(mock));
            }
            """;

        DecisioningCompatibilityStubDiRegistrationScanner.ScanSource(source).Should().BeEmpty();
    }

    [Fact]
    public void Scanner_allows_canonical_service_descriptor_with_legacy_implementing_fixture()
    {
        const string source = """
            using ArchLucid.Contracts.Architecture;
            using ArchLucid.Contracts.Findings;
            using ArchLucid.Contracts.Persistence.Graph;
            using ArchLucid.Decisioning.Interfaces;
            using ArchLucid.Decisioning.Plugins;
            using Microsoft.Extensions.DependencyInjection;
            using Microsoft.Extensions.DependencyInjection.Extensions;
            using FindingsPort = ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator;

            internal static class Fixture
            {
                internal static void Configure(IServiceCollection services) =>
                    services.Replace(ServiceDescriptor.Scoped<FindingsPort, FixtureFindingsSource>());

                private sealed class FixtureFindingsSource
                    : ArchLucid.Decisioning.Interfaces.IFindingsOrchestrator
                {
                    public Task<FindingsSnapshot> GenerateFindingsSnapshotAsync(
                        Guid runId,
                        Guid contextSnapshotId,
                        GraphSnapshot graphSnapshot,
                        CancellationToken ct,
                        FindingAnalysisContext? analysisContext = null) =>
                        throw new NotImplementedException();
                }
            }
            """;

        DecisioningCompatibilityStubDiRegistrationScanner.ScanSource(source).Should().BeEmpty();
    }

    [Fact]
    public void Scanner_detects_namespace_alias_prefix_on_legacy_findings_orchestrator()
    {
        const string source = """
            using Di = ArchLucid.Decisioning.Interfaces;
            using Microsoft.Extensions.DependencyInjection;

            internal static class Fixture
            {
                internal static void Configure(IServiceCollection services) =>
                    services.AddSingleton<Di.IFindingsOrchestrator>(new object());
            }
            """;

        DecisioningCompatibilityStubDiRegistrationScanner.ScanSource(source, useSemanticAnalysis: false)
            .Should()
            .ContainSingle();
    }

    [Fact]
    public void Scanner_detects_typeof_legacy_alias_registration()
    {
        const string source = """
            using ArchLucid.Decisioning.Interfaces;
            using Microsoft.Extensions.DependencyInjection;

            internal static class Fixture
            {
                internal static void Configure(IServiceCollection services) =>
                    services.AddSingleton(typeof(IFindingsOrchestrator), new object());
            }
            """;

        DecisioningCompatibilityStubDiRegistrationScanner.ScanSource(source).Should().ContainSingle();
    }
}