using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Plugins;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using FindingsPort = ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator;

namespace ArchLucid.Api.Tests.Security;

/// <summary>
/// Supplies deterministic findings input for the copied-download rehearsal only.
/// SQL findings persistence, coverage projection, sealing, rendering and access checks are real.
/// This is not a measurement of live product analyzer coverage.
/// </summary>
internal sealed class SealedReviewExportSqlApiFactory : GreenfieldSqlApiFactory
{
    protected override IReadOnlyDictionary<string, string?> GetAdditionalHostConfigurationOverrides() =>
        new Dictionary<string, string?> { ["Hosting:Role"] = "Api" };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Scoped<FindingsPort, FixtureFindingsSource>()));
    }

    private sealed class FixtureFindingsSource(TimeProvider clock, IFindingPayloadValidator validator)
        : ArchLucid.Decisioning.Interfaces.IFindingsOrchestrator
    {
        public Task<FindingsSnapshot> GenerateFindingsSnapshotAsync(
            Guid runId, Guid contextSnapshotId, GraphSnapshot graphSnapshot, CancellationToken ct,
            FindingAnalysisContext? analysisContext = null)
        {
            ct.ThrowIfCancellationRequested();
            GraphNode node = graphSnapshot.Nodes.OrderBy(x => x.NodeId, StringComparer.Ordinal).First();
            List<Finding> findings = [];
            // This engine is refreshed from real capability inputs late in the pipeline.
            // Do not feed a synthetic observation into that workflow.
            foreach (string engineType in BuiltInFindingEngineTypeCatalog.EngineTypeIds
                         .Where(id => id != "required-capability-coverage").Order(StringComparer.Ordinal))
            {
                string rule = $"sealed-export-fixture/{engineType}";
                var finding = new Finding
                {
                    FindingType = "SealedExportFixtureObservation",
                    EngineType = engineType,
                    Category = "Architecture",
                    Severity = FindingSeverity.Info,
                    Classification = FindingClassification.DecisionGradeFinding,
                    EnforcementTier = FindingEnforcementTier.Advisory,
                    PolicyRuleId = rule,
                    Title = $"Synthetic sealed export observation for {engineType}",
                    Rationale = "This finding is deterministic rehearsal input, not live analysis.",
                    RelatedNodeIds = [node.NodeId],
                    Trace = new ExplainabilityTrace { RulesApplied = [rule], GraphNodeIdsExamined = [node.NodeId] },
                };
                validator.Validate(finding);
                findings.Add(finding);
            }

            return Task.FromResult(new FindingsSnapshot
            {
                FindingsSnapshotId = Guid.NewGuid(),
                RunId = runId,
                ContextSnapshotId = contextSnapshotId,
                GraphSnapshotId = graphSnapshot.GraphSnapshotId,
                CreatedUtc = clock.GetUtcNow().UtcDateTime,
                GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
                Findings = findings,
            });
        }
    }
}
