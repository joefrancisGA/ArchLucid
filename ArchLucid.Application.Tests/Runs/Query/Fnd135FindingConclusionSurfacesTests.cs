using System.Text.Json;

using ArchLucid.Application.Findings;
using ArchLucid.Application.Runs.Query.Stages;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Findings;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using Moq;

namespace ArchLucid.Application.Tests.Runs.Query;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd135FindingConclusionSurfacesTests
{
    [Fact]
    public async Task Retained_timeline_fixture_agrees_on_inspect_wire_and_csv_without_editing_evidence()
    {
        using JsonDocument fixture = JsonDocument.Parse(await File.ReadAllTextAsync(FindFixture()));
        Assert.Equal(4, fixture.RootElement.GetArrayLength());
        foreach (JsonElement scenario in fixture.RootElement.EnumerateArray())
        {
            Guid run = Guid.NewGuid();
            string id = $"finding-demo-{run:N}-primary";
            string title = scenario.GetProperty("name").GetString()!;
            var finding = new Finding
            {
                FindingId = id, Title = title, Classification = FindingClassification.DecisionGradeFinding,
            };
            // Use the wire/storage key literally so a renamed production constant cannot change the oracle.
            if (scenario.GetProperty("markerPresent").GetBoolean())
                finding.Properties["Evidence.TemporalConclusionHold.v1"] = scenario.GetProperty("storedValue").GetString()!;
            var snapshot = new FindingsSnapshot { RunId = run, Findings = [finding] };
            var scope = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
            var authority = new Mock<IAuthorityQueryService>(MockBehavior.Strict);
            authority.Setup(v => v.GetRunDetailAsync(scope, run, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RunDetailDto { Run = new RunRecord { RunId = run }, FindingsSnapshot = snapshot });
            var inspect = new InMemoryFindingInspectReadRepository(authority.Object);
            var mapper = new Mock<IFindingTrustLabelMapper>();
            mapper.Setup(v => v.Map(It.IsAny<ArchitectureFinding>(), It.IsAny<AgentTrustContext>()))
                .Returns(new FindingTrustSummary(FindingTrustLabel.EvidenceBacked, "Control trust label"));

            foreach (bool includePayload in new[] { false, true })
            {
                var response = Assert.IsType<FindingInspectResponse>(await inspect.GetInspectAsync(scope, id, default,
                    new FindingInspectReadOptions { IncludeTypedPayload = includePayload, ExpectedRunId = run }));
                JsonElement wire = JsonSerializer.SerializeToElement(FindingInspectTrustLabelEnricher.Enrich(response, mapper.Object),
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));
                string? expected = scenario.GetProperty("expectedHold").GetString();
                Assert.Equal(expected is not null, wire.TryGetProperty("temporalConclusionHold", out JsonElement hold));
                if (expected is not null)
                {
                    Assert.Equal(expected, hold.GetString());
                    Assert.NotEqual("EvidenceBacked", wire.GetProperty("trustLabel").GetString());
                }
                else
                {
                    Assert.Equal("EvidenceBacked", wire.GetProperty("trustLabel").GetString());
                }
            }

            var csv = RunFindingsCsvExportStage.PrepareTemporalBoundRows(new ArchitectureRunDetail(), snapshot.Findings, run, scope);
            bool shouldExport = scenario.GetProperty("expectedCsvRow").GetBoolean();
            Assert.Equal(shouldExport ? 1 : 0, csv.FindingCount);
            Assert.Equal(shouldExport, csv.Render().Contains(title, StringComparison.Ordinal));
            Assert.Equal(scenario.GetProperty("markerPresent").GetBoolean(), finding.Properties.ContainsKey("Evidence.TemporalConclusionHold.v1"));
        }
    }

    private static string FindFixture()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, "tests", "assurance", "fnd135", "finding-conclusion-surfaces.json");
            if (File.Exists(path))
                return path;
        }
        throw new FileNotFoundException("FND-135 finding conclusion surface fixture is absent.");
    }
}
