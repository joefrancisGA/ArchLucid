using System.Text.Json;

using ArchLucid.Application.Integrations.Itsm.Outbound;
using ArchLucid.Application.Runs.Query.Stages;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Decisioning.Findings.Factories;
using ArchLucid.Decisioning.Merge;
using ArchLucid.Decisioning.Services;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Findings;
using ArchLucid.Persistence.Serialization;

using FluentAssertions;

using Xunit.Abstractions;

namespace ArchLucid.Application.Tests.Agents.Evidence;

[Trait("Category", "Unit")]
public sealed partial class AgentInventoryFindingAuthorityTests(ITestOutputHelper cohortOutput)
{
    // Pinned structural baseline: master at 941a662d74, immediately before #8800.
    // Its architect-finding emission decision delegated directly to HasKindBProvenance.
    [Fact]
    public async Task Representative_cohort_compares_legacy_admission_with_verified_authority()
    {
        CohortCase[] cases =
        [
            new("tls-confirmed", AgentInventoryClaimKind.StorageMinimumTls12, "minimumTlsVersion", "TLS1_2"),
            new("network-confirmed", AgentInventoryClaimKind.PublicNetworkAccessDisabled, "publicNetworkAccess", "Disabled"),
            new("shared-key-confirmed", AgentInventoryClaimKind.StorageSharedKeyAccessDisabled, "allowSharedKeyAccess", "false"),
            new("tls-contradicted", AgentInventoryClaimKind.StorageMinimumTls12, "minimumTlsVersion", "TLS1_0", WithheldFindingReasons.IndependentFactContradicted),
            new("network-contradicted", AgentInventoryClaimKind.PublicNetworkAccessDisabled, "publicNetworkAccess", "Enabled", WithheldFindingReasons.IndependentFactContradicted),
            new("shared-key-contradicted", AgentInventoryClaimKind.StorageSharedKeyAccessDisabled, "allowSharedKeyAccess", "true", WithheldFindingReasons.IndependentFactContradicted),
            new("missing", AgentInventoryClaimKind.StorageMinimumTls12, "minimumTlsVersion", null, WithheldFindingReasons.IndependentFactUnverified),
            new("stale", AgentInventoryClaimKind.StorageMinimumTls12, "minimumTlsVersion", "TLS1_2", WithheldFindingReasons.IndependentFactUnverified),
            new("foreign-project", AgentInventoryClaimKind.PublicNetworkAccessDisabled, "publicNetworkAccess", "Disabled", WithheldFindingReasons.IndependentFactUnverified),
            new("revoked", AgentInventoryClaimKind.StorageSharedKeyAccessDisabled, "allowSharedKeyAccess", "false", WithheldFindingReasons.IndependentFactUnverified),
            new("wrong-run", AgentInventoryClaimKind.StorageMinimumTls12, "minimumTlsVersion", "TLS1_2", WithheldFindingReasons.IndependentFactUnverified),
            new("citation-only", AgentInventoryClaimKind.Unspecified, "minimumTlsVersion", "TLS1_2", WithheldFindingReasons.IndependentFactUnverified),
            new("shared-key-prose", AgentInventoryClaimKind.Unspecified, "allowSharedKeyAccess", "false", WithheldFindingReasons.ProvenanceHoldEmission),
            new("no-citation", AgentInventoryClaimKind.Unspecified, "minimumTlsVersion", "TLS1_2", WithheldFindingReasons.ProseOnlyEmission),
        ];

        List<CohortOutcome> rows = [];
        var repository = new InMemoryAgentResultRepository(new InMemoryAgentResultEnrichmentRepository());

        foreach (CohortCase test in cases)
        {
            var fixture = new Fixture(test.Key, test.Value, stale: test.Id == "stale", foreign: test.Id == "foreign-project");

            if (test.Id == "revoked")
                fixture.Shares.SetupShare(false);

            AgentResult result = fixture.Parse(test.Kind);
            ArchitectureFinding proposal = result.Findings.Should().ContainSingle().Which;
            proposal.FindingId = test.Id;
            proposal.PolicyRuleId = null;

            if (test.Id == "wrong-run")
                result.RunId = Guid.NewGuid().ToString("D");

            if (test.Id == "shared-key-prose")
                proposal.Message = "allowSharedKeyAccess=false";

            if (test.Id == "no-citation")
                proposal.EvidenceRefs.Clear();

            bool before = AgentArchitectureFindingProvenanceValidator.HasKindBProvenance(proposal);
            before.Should().Be(test.Id != "no-citation", test.Id);

            // The separate #8801 direct-intake control must still hold the raw Shared Key assertion.

            if (test.Id == "shared-key-prose")
            {
                var submitted = new AgentResult { ResultId = "direct-intake", Findings = [proposal] };
                AgentArchitectureFindingEmissionGate.HoldUnverifiedInventoryAssertions(submitted);
                submitted.Findings.Should().BeEmpty();
                submitted.WithheldFindings.Should().ContainSingle();
            }

            await fixture.EnrichAsync(result);
            await repository.CreateAsync(result);
            AgentResult persisted = (await repository.GetByRunIdAsync(fixture.Scope, result.RunId)).Should().ContainSingle().Which;
            AgentResult stored = JsonSerializer.Deserialize<AgentResult>(
                JsonSerializer.Serialize(persisted, ContractJson.Default), AgentResultJsonSerialization.DeserializeOptions)!;
            var snapshot = new FindingsSnapshot { RunId = fixture.Run };
            FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(snapshot,
                stored.Findings.Select(finding => FindingFactory.CreateFromAgentArchitectureFinding(finding, stored)).ToArray(),
                TimeProvider.System);
            bool retained = snapshot.Findings.Count == 1;
            bool exportable = RunFindingsCsvExportStage.PrepareAuthorizedFindingRows(
                new ArchitectureRunDetail { Results = [stored] }, fixture.Run, fixture.Scope)
                .Results.Single().Findings.Count == 1;
            retained.Should().Be(test.ExpectedHold is null, test.Id);
            exportable.Should().Be(retained, test.Id);
            // Supply denied rows to the outbound gate even when they never made it into the snapshot.
            stored.Findings.Count.Should().BeLessThanOrEqualTo(1,
                "this test assumes the cohort produces at most one stored finding; update the selection logic if multiple findings are expected");
            ArchitectureFinding candidate = stored.Findings.Count == 1 ? stored.Findings[0] : proposal;
            Finding outbound = FindingFactory.CreateFromAgentArchitectureFinding(candidate, stored);
            var inspect = new FindingInspectResponse
            {
                RunId = fixture.Run,
                FindingType = outbound.FindingType,
                DecisionRuleId = "agent-inventory-cohort",
                TypedPayload = retained
                    ? JsonSerializer.Deserialize<JsonElement>(FindingPayloadJsonCodec.SerializePayload(outbound.Payload)!)
                    : JsonSerializer.SerializeToElement(candidate, ContractJson.Default),
            };
            bool itsmAllowed = ItsmFindingAuthorityPayloadMapper.AllowsAgentInventoryExport(inspect, fixture.Scope);
            itsmAllowed.Should().Be(retained, test.Id);

            if (retained)
            {
                Finding published = snapshot.Findings.Should().ContainSingle().Which;
                published.EnforcementTier.Should().Be(FindingEnforcementTier.Advisory);
                published.Severity.Should().Be(FindingSeverity.Info);
                (await fixture.CommitAsync(published)).Should().BeEmpty();
                stored.WithheldFindings.Should().BeEmpty();
                var ticket = ItsmFindingAuthorityPayloadMapper.BuildSummaryAndDescription(
                    candidate.FindingId, fixture.Run, inspect.TypedPayload, null, []);
                ticket.Summary.Should().Be(candidate.InventoryClaim!.VerifiedStatement);
                ticket.Description.Should().NotContain("no external access is possible");
                var foreignProject = new ScopeContext
                {
                    TenantId = fixture.Scope.TenantId, WorkspaceId = fixture.Scope.WorkspaceId, ProjectId = Guid.NewGuid(),
                };
                ItsmFindingAuthorityPayloadMapper.AllowsAgentInventoryExport(inspect, foreignProject).Should().BeFalse();
                var noReceipt = new FindingInspectResponse { RunId = fixture.Run, FindingType = inspect.FindingType,
                    DecisionRuleId = inspect.DecisionRuleId };
                ItsmFindingAuthorityPayloadMapper.AllowsAgentInventoryExport(noReceipt, fixture.Scope).Should().BeFalse();
            }
            else
            {
                snapshot.Findings.Should().BeEmpty();
                stored.WithheldFindings.Should().ContainSingle().Which.Reason.Should().Be(test.ExpectedHold);
            }

            rows.Add(new(test.Id, before, retained, exportable, itsmAllowed, stored.WithheldFindings.SingleOrDefault()?.Reason));
        }

        rows.Count(row => row.LegacyCitationAdmitted).Should().Be(13);
        rows.Count(row => row.AuthorityAdmitted).Should().Be(3);
        rows.Count(row => row.CsvAdmitted).Should().Be(3);
        rows.Count(row => row.ItsmAdmitted).Should().Be(3);
        rows.Count(row => row.WithheldReason == WithheldFindingReasons.IndependentFactContradicted).Should().Be(3);
        rows.Count(row => row.WithheldReason is not null && row.WithheldReason != WithheldFindingReasons.IndependentFactContradicted)
            .Should().Be(8);

        Finding[] controls = new[] { "policy-control", "topology-control" }.Select(id => new Finding
        {
            FindingId = id,
            FindingType = id == "policy-control" ? "DeterministicPolicy" : "DeterministicTopology",
            Title = id,
            RelatedNodeIds = ["bound-node"],
            Trace = new ExplainabilityTrace { RulesApplied = [id + "-rule"] },
            Classification = FindingClassification.DecisionGradeFinding,
        }).ToArray();
        var controlSnapshot = new FindingsSnapshot();
        FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(controlSnapshot, controls, TimeProvider.System);
        DecisionGradeFindingProvenanceValidator.GetViolations(controlSnapshot).Should().BeEmpty();
        controlSnapshot.Findings.Select(finding => (finding.FindingId, finding.Classification))
            .Should().BeEquivalentTo(controls.Select(finding => (finding.FindingId, finding.Classification)));

        cohortOutput.WriteLine(JsonSerializer.Serialize(new { Cases = rows, DeterministicControlsUnchanged = controls.Length }));
    }

    private sealed record CohortCase(string Id, AgentInventoryClaimKind Kind, string Key, string? Value, string? ExpectedHold = null);

    private sealed record CohortOutcome(string Case, bool LegacyCitationAdmitted, bool AuthorityAdmitted,
        bool CsvAdmitted, bool ItsmAdmitted, string? WithheldReason);
}
