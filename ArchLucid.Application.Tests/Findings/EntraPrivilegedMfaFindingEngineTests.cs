using System.IO.Compression;
using System.Text;

using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.Payloads;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Compliance.Loaders;
using ArchLucid.Decisioning.Compliance.Models;
using ArchLucid.Decisioning.Models;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class EntraPrivilegedMfaFindingEngineTests
{
    private const string CompliantPolicies =
        """
        [
          {
            "state": "enabled",
            "conditions": { "roles": { "includeRoles": [ "62a94d76-088e-4428-bba9-7213eebf6501" ] } },
            "grantControls": {
              "authenticationStrength": {
                "allowedCombinations": [ "phishingResistant" ]
              }
            }
          }
        ]
        """;

    private const string WeakPolicies =
        """
        [
          {
            "state": "enabled",
            "conditions": { "roles": { "includeRoles": [ "role-a" ] } },
            "grantControls": { "operator": "AND", "builtInControls": [ "mfa" ] }
          }
        ]
        """;

    private static readonly ScopeContext TestScope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public async Task AnalyzeAsync_when_disabled_returns_empty()
    {
        EntraPrivilegedMfaFindingEngine engine = CreateEngine(enabled: false, CreatePackage("[]", CompliantPolicies));

        IReadOnlyList<Finding> findings = await engine.AnalyzeAsync(new GraphSnapshot(), null, CancellationToken.None);

        findings.Should().BeEmpty();
    }

    [Fact]
    public async Task AnalyzeAsync_compliant_export_emits_no_pass_finding()
    {
        AzureExtractorPackageDownloadRecord package = CreatePackage("[]", CompliantPolicies);
        (EntraPrivilegedMfaFindingEngine engine, FindingAnalysisContext context) =
            CreateEngineWithContext(enabled: true, package);

        IReadOnlyList<Finding> findings = await engine.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        findings.Should().BeEmpty();
    }

    [Fact]
    public async Task AnalyzeAsync_noncompliant_export_emits_sec_base_001_finding()
    {
        AzureExtractorPackageDownloadRecord package = CreatePackage("[]", WeakPolicies);
        (EntraPrivilegedMfaFindingEngine engine, FindingAnalysisContext context) =
            CreateEngineWithContext(enabled: true, package);

        IReadOnlyList<Finding> findings = await engine.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.EngineType.Should().Be(EntraPrivilegedMfaFindingEngine.RegisteredEngineType);
        finding.PolicyRuleId.Should().Be("sec-base-001");
        finding.Payload.Should().BeOfType<RequirementFindingPayload>()
            .Which.RequirementText.Should().Contain("phishing-resistant MFA");
    }

    [Fact]
    public async Task AnalyzeAsync_missing_conditional_access_emits_insufficient_evidence()
    {
        AzureExtractorPackageDownloadRecord package = CreatePackage("[]", null);
        (EntraPrivilegedMfaFindingEngine engine, FindingAnalysisContext context) =
            CreateEngineWithContext(enabled: true, package);

        IReadOnlyList<Finding> findings = await engine.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.Title.Should().Contain("insufficient export evidence");
        finding.Payload.Should().BeOfType<RequirementFindingPayload>()
            .Which.RequirementText.Should().Contain("conditional-access-policies.json (missing)");
    }

    [Fact]
    public async Task AnalyzeAsync_unparseable_conditional_access_emits_insufficient_evidence()
    {
        AzureExtractorPackageDownloadRecord package = CreatePackage("[]", "{not-valid-json");
        (EntraPrivilegedMfaFindingEngine engine, FindingAnalysisContext context) =
            CreateEngineWithContext(enabled: true, package);

        IReadOnlyList<Finding> findings = await engine.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.Title.Should().Contain("insufficient export evidence");
        finding.Payload.Should().BeOfType<RequirementFindingPayload>()
            .Which.RequirementText.Should().Contain("conditional-access-policies.json (unreadable or unparseable)");
        finding.Trace.DecisionsTaken.Should().ContainSingle()
            .Which.Should().Contain("missing or unreadable");
    }

    [Fact]
    public async Task AnalyzeAsync_respects_policy_gate_when_sec_base_001_filtered_out()
    {
        AzureExtractorPackageDownloadRecord package = CreatePackage("[]", WeakPolicies);
        (EntraPrivilegedMfaFindingEngine engine, FindingAnalysisContext context) = CreateEngineWithContext(
            enabled: true,
            package,
            CreatePack("sec-base-036"));

        IReadOnlyList<Finding> findings = await engine.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        findings.Should().BeEmpty();
    }

    private static (EntraPrivilegedMfaFindingEngine Engine, FindingAnalysisContext Context) CreateEngineWithContext(
        bool enabled,
        AzureExtractorPackageDownloadRecord package,
        ComplianceRulePack? rulePack = null)
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(static provider => provider.GetCurrentScope()).Returns(TestScope);

        Mock<IAzureExtractorPackageRepository> packageRepository = new();
        packageRepository
            .Setup(static repository =>
                repository.TryGetLatestCollectionTimestampUtcInScopeAsync(
                    It.IsAny<ScopeContext>(),
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(DateTime.UtcNow);
        packageRepository
            .Setup(repo => repo.TryGetDownloadByPackageIdAsync(
                It.IsAny<ScopeContext>(),
                package.PackageId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(package);

        FindingAnalysisContext context =
            EffectfulFindingEngineTestSupport.CreateAzurePinnedContext(package.PackageId);

        EntraPrivilegedMfaFindingEngine engine = new(
            scopeProvider.Object,
            packageRepository.Object,
            new StubComplianceRulePackProvider(rulePack ?? CreatePack("sec-base-001")),
            TimeProvider.System,
            Options.Create(new RoiCostEvidenceFreshnessOptions { StaleAfterDays = 30 }),
            Options.Create(new EntraPrivilegedMfaFindingOptions { Enabled = enabled }));

        return (engine, context);
    }

    private static EntraPrivilegedMfaFindingEngine CreateEngine(
        bool enabled,
        AzureExtractorPackageDownloadRecord package,
        ComplianceRulePack? rulePack = null) =>
        CreateEngineWithContext(enabled, package, rulePack).Engine;

    private static AzureExtractorPackageDownloadRecord CreatePackage(string directoryRolesJson, string? policiesJson)
    {
        List<(string Name, string Content)> entries = [("directory-role-assignments.json", directoryRolesJson)];

        if (policiesJson is not null)
            entries.Add(("conditional-access-policies.json", policiesJson));

        return new AzureExtractorPackageDownloadRecord
        {
            PackageId = Guid.NewGuid(),
            PackageBytes = BuildZip(entries.ToArray()),
        };
    }

    private static byte[] BuildZip(params (string Name, string Content)[] entries)
    {
        using MemoryStream zipStream = new();

        using (ZipArchive archive = new(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach ((string name, string content) in entries)
            {
                ZipArchiveEntry entry = archive.CreateEntry(name, CompressionLevel.Optimal);

                using Stream entryStream = entry.Open();

                entryStream.Write(Encoding.UTF8.GetBytes(content));
            }
        }

        return zipStream.ToArray();
    }

    private static ComplianceRulePack CreatePack(params string[] ruleIds) =>
        new()
        {
            RulePackId = "entra-mfa-policy-test",
            Name = "Entra MFA policy test",
            Version = "1",
            Rules = ruleIds
                .Select(
                    static ruleId => new ComplianceRule
                    {
                        RuleId = ruleId,
                        ControlId = "c",
                        ControlName = "n",
                        AppliesToCategory = "cat",
                        RequiredNodeType = "t",
                        RequiredEdgeType = "e",
                        Description = "d",
                    })
                .ToList(),
        };

    private sealed class StubComplianceRulePackProvider(ComplianceRulePack pack) : IComplianceRulePackProvider
    {
        private readonly ComplianceRulePack _pack = pack ?? throw new ArgumentNullException(nameof(pack));

        public Task<ComplianceRulePack> GetRulePackAsync(CancellationToken ct) => Task.FromResult(_pack);
    }
}