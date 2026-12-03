using ArchLucid.Application.Pilots;
using ArchLucid.Application.Reporting;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Explanation;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Contracts.Pilots;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Pilots;

[Trait("Suite", "Core")]
public sealed class SponsorDecisionDeltaNoveltyResolverTests
{
    [Fact]
    public void Resolve_when_audit_row_basis_unresolved_does_not_claim_pilot_strict_attested_evidence_class()
    {
        ArchitectureRunDetail detail = BuildDetail(isCommitted: true, includeFindings: true);
        ProofPackageCompletenessResponse proof = new()
        {
            AgentOutputPilotStrictEvidenceSatisfied = true,
            LlmCallCountResolved = true,
            AuditRowCountResolved = false,
            DemoTenantWarningRequired = false,
            BuyerSafeRedactionProfile = "tenant-default",
        };

        SponsorDecisionDeltaNoveltyResult result = SponsorDecisionDeltaNoveltyResolver.Resolve(
            detail,
            BuildDeltas(),
            proof,
            BuildGate());

        result.EvidenceClassLabel.Should().Be("Persisted run proof — audit row basis unresolved");
        result.EvidenceClassLabel.Should().NotContain("PilotStrict posture attested");
        result.ConfidenceBasisSummary.Should().Contain("audit row count resolved: no");
    }

    [Fact]
    public void Resolve_when_audit_row_basis_unresolved_on_deltas_uses_deltas_not_stale_proof_flag()
    {
        ArchitectureRunDetail detail = BuildDetail(isCommitted: true, includeFindings: true);
        ProofPackageCompletenessResponse proof = new()
        {
            AgentOutputPilotStrictEvidenceSatisfied = true,
            LlmCallCountResolved = true,
            AuditRowCountResolved = true,
            DemoTenantWarningRequired = false,
            BuyerSafeRedactionProfile = "tenant-default",
        };

        PilotRunDeltas deltas = BuildDeltas() with { AuditRowCountResolved = false };

        SponsorDecisionDeltaNoveltyResult result = SponsorDecisionDeltaNoveltyResolver.Resolve(
            detail,
            deltas,
            proof,
            BuildGate());

        result.EvidenceClassLabel.Should().Be("Persisted run proof — audit row basis unresolved");
        result.ConfidenceBasisSummary.Should().Contain("audit row count resolved: no");
    }

    [Fact]
    public void Resolve_non_obvious_rationale_when_demo_on_deltas_uses_deltas_not_stale_proof_flag()
    {
        ArchitectureRunDetail detail = BuildDetail(isCommitted: true, includeFindings: true);
        ProofPackageCompletenessResponse proof = new()
        {
            AgentOutputPilotStrictEvidenceSatisfied = true,
            LlmCallCountResolved = true,
            AuditRowCountResolved = true,
            DemoTenantWarningRequired = false,
            BuyerSafeRedactionProfile = "tenant-default",
        };
        PilotRunDeltas deltas = BuildDeltas() with { IsDemoTenant = true };

        SponsorDecisionDeltaNoveltyResult result = SponsorDecisionDeltaNoveltyResolver.Resolve(
            detail,
            deltas,
            proof,
            BuildGate());

        result.NonObviousRationale.Should().Contain("Demo-derived output");
        result.NoveltyConfidence.Should().Be(SponsorNoveltyConfidence.NotAssessed);
    }

    [Fact]
    public void Resolve_when_committed_with_findings_emits_partial_or_strong_novelty()
    {
        ArchitectureRunDetail detail = BuildDetail(isCommitted: true, includeFindings: true);
        PilotRunDeltas deltas = BuildDeltas();
        ProofPackageCompletenessResponse proof = BuildProof();
        PilotBuyerSafeEvidenceGateResult gate = BuildGate();

        SponsorDecisionDeltaNoveltyResult result = SponsorDecisionDeltaNoveltyResolver.Resolve(
            detail,
            deltas,
            proof,
            gate);

        result.DecisionDeltaSummary.Should().Contain("Error");
        result.NonObviousRationale.Should().NotBeNullOrWhiteSpace();
        result.NoveltyConfidence.Should().BeOneOf(
            SponsorNoveltyConfidence.Partial,
            SponsorNoveltyConfidence.Strong);
        result.EvidenceClassLabel.Should().Contain("PilotStrict");
        result.ConfidenceBasisSummary.Should().Contain("blind principal-architect sessions");
    }

    [Theory]
    [InlineData(false, true, SponsorNoveltyConfidence.Partial)]
    [InlineData(true, false, SponsorNoveltyConfidence.Partial)]
    [InlineData(true, true, SponsorNoveltyConfidence.Strong)]
    public void Resolve_requires_packaged_and_live_trace_basis_for_strong_novelty(
        bool proofLlmResolved,
        bool proofAuditResolved,
        SponsorNoveltyConfidence expected)
    {
        ArchitectureRunDetail detail = BuildDetail(isCommitted: true, includeFindings: true);
        detail.Results.Single().Findings.Add(new ArchitectureFinding
        {
            FindingId = "f2",
            Severity = FindingSeverity.Error,
            Category = "Reliability",
            Message = "Restore evidence is missing.",
            EvidenceRefs = ["doc:restore-review"],
            EvaluationConfidenceScore = 90,
            ConfidenceLevel = FindingConfidenceLevel.High,
        });
        PilotRunDeltas deltas = BuildDeltas() with { AuditRowCountResolved = true };
        ProofPackageCompletenessResponse proof = new()
        {
            AgentOutputPilotStrictEvidenceSatisfied = true,
            LlmCallCountResolved = proofLlmResolved,
            AuditRowCountResolved = proofAuditResolved,
            BuyerSafeRedactionProfile = "tenant-default",
        };

        SponsorDecisionDeltaNoveltyResult result =
            SponsorDecisionDeltaNoveltyResolver.Resolve(detail, deltas, proof, BuildGate());

        result.NoveltyConfidence.Should().Be(expected);
    }

    [Fact]
    public void Resolve_when_uncommitted_marks_decision_delta_not_attested()
    {
        ArchitectureRunDetail detail = BuildDetail(isCommitted: false, includeFindings: false);
        PilotRunDeltas deltas = BuildDeltas();
        ProofPackageCompletenessResponse proof = BuildProof();
        PilotBuyerSafeEvidenceGateResult gate = BuildGate();

        SponsorDecisionDeltaNoveltyResult result = SponsorDecisionDeltaNoveltyResolver.Resolve(
            detail,
            deltas,
            proof,
            gate);

        result.DecisionDeltaSummary.Should().Contain("not committed");
        result.NoveltyConfidence.Should().Be(SponsorNoveltyConfidence.NotAssessed);
    }

    [Fact]
    public void Resolve_when_sparse_agent_results_prefers_snapshot_material_findings()
    {
        ArchitectureRunDetail detail = BuildDetail(isCommitted: true, includeFindings: false);
        detail.Results.Add(
            new AgentResult
            {
                TaskId = "t-partial",
                RunId = "r1",
                Findings =
                [
                    new ArchitectureFinding
                    {
                        FindingId = "agent-advisory",
                        Severity = FindingSeverity.Info,
                        Category = "General",
                        Message = "partial agent output",
                    },
                ],
            });

        PilotRunDeltas deltas = BuildDeltas() with
        {
            SponsorNarrativeFindings =
            [
                new ArchitectureFinding
                {
                    FindingId = "snapshot-critical",
                    Severity = FindingSeverity.Critical,
                    Category = "Security",
                    Message = "Rotate storage account keys from snapshot",
                    EvidenceRefs = ["trace:trace-1"],
                    EvaluationConfidenceScore = 82,
                    ConfidenceLevel = FindingConfidenceLevel.High,
                },
                new ArchitectureFinding
                {
                    FindingId = "snapshot-warning",
                    Severity = FindingSeverity.Warning,
                    Category = "Cost",
                    Message = "Right-size underused compute from snapshot",
                },
            ],
        };

        ProofPackageCompletenessResponse proof = BuildProof();
        PilotBuyerSafeEvidenceGateResult gate = BuildGate();

        SponsorDecisionDeltaNoveltyResult result = SponsorDecisionDeltaNoveltyResolver.Resolve(
            detail,
            deltas,
            proof,
            gate);

        result.DecisionDeltaSummary.Should().Contain("Critical");
        result.DecisionDeltaSummary.Should().Contain("Rotate storage account keys from snapshot");
        result.DecisionDeltaSummary.Should().NotContain("partial agent output");
    }

    [Fact]
    public void Resolve_when_agent_over_counts_but_snapshot_has_higher_severity_prefers_snapshot_narrative()
    {
        ArchitectureRunDetail detail = BuildDetail(isCommitted: true, includeFindings: false);
        detail.Results.Add(
            new AgentResult
            {
                TaskId = "t-agent-noise",
                RunId = "r1",
                Findings =
                [
                    new ArchitectureFinding
                    {
                        FindingId = "agent-info-1",
                        Severity = FindingSeverity.Info,
                        Category = "General",
                        Message = "agent noise one",
                    },
                    new ArchitectureFinding
                    {
                        FindingId = "agent-info-2",
                        Severity = FindingSeverity.Info,
                        Category = "General",
                        Message = "agent noise two",
                    },
                    new ArchitectureFinding
                    {
                        FindingId = "agent-info-3",
                        Severity = FindingSeverity.Info,
                        Category = "General",
                        Message = "agent noise three",
                    },
                ],
            });

        PilotRunDeltas deltas = BuildDeltas() with
        {
            SponsorNarrativeFindings =
            [
                new ArchitectureFinding
                {
                    FindingId = "snapshot-critical",
                    Severity = FindingSeverity.Critical,
                    Category = "Security",
                    Message = "Rotate storage account keys from snapshot",
                    EvidenceRefs = ["trace:trace-1"],
                },
                new ArchitectureFinding
                {
                    FindingId = "snapshot-warning",
                    Severity = FindingSeverity.Warning,
                    Category = "Cost",
                    Message = "Right-size underused compute from snapshot",
                },
            ],
            FindingsBySeverity =
            [
                new KeyValuePair<string, int>("Critical", 1),
                new KeyValuePair<string, int>("Warning", 1),
            ],
        };

        SponsorDecisionDeltaNoveltyResult result = SponsorDecisionDeltaNoveltyResolver.Resolve(
            detail,
            deltas,
            BuildProof(),
            BuildGate());

        result.DecisionDeltaSummary.Should().Contain("Critical");
        result.DecisionDeltaSummary.Should().Contain("Rotate storage account keys from snapshot");
        result.DecisionDeltaSummary.Should().NotContain("agent noise");
    }

    [Fact]
    public void Resolve_when_equal_count_agent_and_snapshot_prefers_higher_severity_snapshot_finding()
    {
        ArchitectureRunDetail detail = BuildDetail(isCommitted: true, includeFindings: false);
        detail.Results.Add(
            new AgentResult
            {
                TaskId = "t-agent-warning",
                RunId = "r1",
                Findings =
                [
                    new ArchitectureFinding
                    {
                        FindingId = "agent-warning",
                        Severity = FindingSeverity.Warning,
                        Category = "Cost",
                        Message = "agent warning finding",
                    },
                ],
            });

        PilotRunDeltas deltas = BuildDeltas() with
        {
            SponsorNarrativeFindings =
            [
                new ArchitectureFinding
                {
                    FindingId = "snapshot-error",
                    Severity = FindingSeverity.Error,
                    Category = "Security",
                    Message = "Rotate storage account keys from snapshot",
                    EvidenceRefs = ["trace:trace-1"],
                    EvaluationConfidenceScore = 82,
                    ConfidenceLevel = FindingConfidenceLevel.High,
                },
            ],
        };

        ProofPackageCompletenessResponse proof = BuildProof();
        PilotBuyerSafeEvidenceGateResult gate = BuildGate();

        SponsorDecisionDeltaNoveltyResult result = SponsorDecisionDeltaNoveltyResolver.Resolve(
            detail,
            deltas,
            proof,
            gate);

        result.DecisionDeltaSummary.Should().Contain("Error");
        result.DecisionDeltaSummary.Should().Contain("Rotate storage account keys from snapshot");
        result.DecisionDeltaSummary.Should().NotContain("agent warning finding");
    }

    [Fact]
    public void Resolve_when_agent_results_empty_uses_sponsor_narrative_findings_from_deltas()
    {
        ArchitectureRunDetail detail = BuildDetail(isCommitted: true, includeFindings: false);
        PilotRunDeltas deltas = BuildDeltas() with
        {
            SponsorNarrativeFindings =
            [
                new ArchitectureFinding
                {
                    FindingId = "f-snapshot",
                    Severity = FindingSeverity.Error,
                    Category = "Security",
                    Message = "Rotate storage account keys from snapshot",
                    EvidenceRefs = ["trace:trace-1"],
                    EvaluationConfidenceScore = 82,
                    ConfidenceLevel = FindingConfidenceLevel.High,
                },
            ],
        };
        ProofPackageCompletenessResponse proof = BuildProof();
        PilotBuyerSafeEvidenceGateResult gate = BuildGate();

        SponsorDecisionDeltaNoveltyResult result = SponsorDecisionDeltaNoveltyResolver.Resolve(
            detail,
            deltas,
            proof,
            gate);

        result.DecisionDeltaSummary.Should().Contain("Error");
        result.DecisionDeltaSummary.Should().Contain("Rotate storage account keys from snapshot");
        result.NoveltyConfidence.Should().NotBe(SponsorNoveltyConfidence.NotAssessed);
    }

    [Fact]
    public void Markdown_formatter_emits_required_section_headings()
    {
        SponsorDecisionDeltaNoveltyResult result = new(
            "1. **Error** (Security) — rotate keys",
            "Evidence references present.",
            SponsorNoveltyConfidence.Partial,
            "Persisted run proof with PilotStrict posture attested",
            "active findings: 1; PilotStrict posture: satisfied");

        System.Text.StringBuilder sb = new();
        SponsorDecisionDeltaNoveltyMarkdownFormatter.AppendMarkdownSections(sb, result);
        string markdown = sb.ToString();

        markdown.Should().Contain(SponsorDecisionDeltaNoveltyResolver.DecisionDeltaSectionHeading);
        markdown.Should().Contain(SponsorDecisionDeltaNoveltyResolver.NoveltyConfidenceSectionHeading);
        markdown.Should().Contain("**Confidence:** **Partial**");
        markdown.Should().Contain("**Evidence class:**");
    }

    [Fact]
    public void Resolve_when_finding_message_is_blank_uses_not_stored_label()
    {
        ArchitectureRunDetail detail = BuildDetail(isCommitted: true, includeFindings: true);
        detail.Results[0].Findings[0].Message = "   ";

        SponsorDecisionDeltaNoveltyResult result = SponsorDecisionDeltaNoveltyResolver.Resolve(
            detail,
            BuildDeltas(),
            BuildProof(),
            BuildGate());

        result.DecisionDeltaSummary.Should().Contain(ArchitectureRunFindingsCsvFormatter.FindingMessageNotStoredLabel);
        result.DecisionDeltaSummary.Should().NotContain("(no message)");
    }

    [Fact]
    public void Resolve_when_committed_with_empty_material_findings_does_not_claim_no_change_decision()
    {
        ArchitectureRunDetail detail = BuildDetail(isCommitted: true, includeFindings: false);

        SponsorDecisionDeltaNoveltyResult result = SponsorDecisionDeltaNoveltyResolver.Resolve(
            detail,
            BuildDeltas(),
            BuildProof(),
            BuildGate());

        result.DecisionDeltaSummary.Should().Be(PilotSponsorMaterialFindingsHonestyCopy.MaterialFindingsSetStoredEmpty);
        result.DecisionDeltaSummary.Should().NotContain("did not surface a material recommended change");
    }

    private static ArchitectureRunDetail BuildDetail(bool isCommitted, bool includeFindings)
    {
        GoldenManifest? manifest = isCommitted
            ? new GoldenManifest
            {
                RunId = "r1",
                SystemName = "SysA",
                Metadata = new ManifestMetadata
                {
                    ManifestVersion = "v1",
                    CreatedUtc = new DateTime(2026, 4, 1, 0, 10, 0, DateTimeKind.Utc),
                },
                Governance = new ManifestGovernance(),
            }
            : null;

        List<AgentResult> results = [];

        if (includeFindings)
        {
            results.Add(
                new AgentResult
                {
                    TaskId = "t1",
                    RunId = "r1",
                    Findings =
                    [
                        new ArchitectureFinding
                        {
                            FindingId = "f1",
                            Severity = FindingSeverity.Error,
                            Category = "Security",
                            Message = "Rotate storage account keys",
                            EvidenceRefs = ["doc:security-baseline"],
                            EvaluationConfidenceScore = 82,
                            ConfidenceLevel = FindingConfidenceLevel.High,
                        },
                    ],
                });
        }

        return new ArchitectureRunDetail
        {
            Run = new ArchitectureRun
            {
                RunId = "r1",
                Status = isCommitted ? ArchitectureRunStatus.Committed : ArchitectureRunStatus.ReadyForCommit,
                CreatedUtc = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
                CurrentManifestVersion = isCommitted ? "v1" : null,
            },
            Manifest = manifest,
            Results = results,
        };
    }

    private static PilotRunDeltas BuildDeltas() =>
        new()
        {
            LlmCallCount = 3,
            LlmCallCountResolved = true,
            TopFindingEvidenceChain = new FindingEvidenceChainResponse
            {
                RunId = "r1",
                FindingId = "f1",
                ManifestVersion = "v1",
            },
            IsDemoTenant = false,
            AgentOutputPilotStrictSignalsResolved = true,
            AgentOutputPilotStrictViolatesSponsorEvidence = false,
        };

    private static ProofPackageCompletenessResponse BuildProof() =>
        new()
        {
            AgentOutputPilotStrictEvidenceSatisfied = true,
            LlmCallCountResolved = true,
            AuditRowCountResolved = true,
            DemoTenantWarningRequired = false,
            BuyerSafeRedactionProfile = "tenant-default",
        };

    private static PilotBuyerSafeEvidenceGateResult BuildGate() =>
        new(
            PilotBuyerSafeEvidencePublishingTier.Complete,
            ProofPackageSendability.Sendable,
            DemoGaps: [],
            HardGaps: [],
            SoftGaps: []);
}
