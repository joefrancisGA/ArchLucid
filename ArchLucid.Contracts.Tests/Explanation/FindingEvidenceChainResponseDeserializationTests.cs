using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Explanation;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Explanation;

[Trait("Category", "Unit")]
public sealed class FindingEvidenceChainResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_forensic_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "runId": "run-1",
              "findingId": "finding-1",
              "relatedGraphNodeIds": null,
              "agentExecutionTraceIds": null,
              "retrievalGroundingTraceIds": null,
              "agentTracePointers": null,
              "retrievalGroundingPointers": null,
              "auditCorrelationIds": null
            }
            """;

        FindingEvidenceChainResponse response =
            JsonSerializer.Deserialize<FindingEvidenceChainResponse>(json, ContractJson.CamelCaseCompact)!;

        response.RelatedGraphNodeIds.Should().NotBeNull().And.BeEmpty();
        response.AgentExecutionTraceIds.Should().NotBeNull().And.BeEmpty();
        response.RetrievalGroundingTraceIds.Should().NotBeNull().And.BeEmpty();
        response.AgentTracePointers.Should().NotBeNull().And.BeEmpty();
        response.RetrievalGroundingPointers.Should().NotBeNull().And.BeEmpty();
        response.AuditCorrelationIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_populated_forensic_pointers_retains_trace_identity_and_provenance()
    {
        const string json = """
            {
              "runId": "run-1",
              "findingId": "finding-1",
              "agentTracePointers": [
                { "traceId": "agent-1", "provenanceCorrelationId": "correlation-1", "fullResponseBlobAvailable": true }
              ],
              "retrievalGroundingPointers": [
                { "traceId": "retrieval-1", "agentExecutionTraceId": "agent-1", "citationCoverage": 0.75 }
              ],
              "auditCorrelationIds": ["correlation-1"]
            }
            """;

        FindingEvidenceChainResponse response =
            JsonSerializer.Deserialize<FindingEvidenceChainResponse>(json, ContractJson.CamelCaseCompact)!;

        FindingForensicAgentTracePointer agent = response.AgentTracePointers.Should().ContainSingle().Which;
        agent.TraceId.Should().Be("agent-1");
        agent.ProvenanceCorrelationId.Should().Be("correlation-1");
        agent.FullResponseBlobAvailable.Should().BeTrue();

        FindingForensicRetrievalGroundingPointer retrieval = response.RetrievalGroundingPointers.Should().ContainSingle().Which;
        retrieval.TraceId.Should().Be("retrieval-1");
        retrieval.AgentExecutionTraceId.Should().Be(agent.TraceId);
        retrieval.CitationCoverage.Should().Be(0.75);
        response.AuditCorrelationIds.Should().Equal("correlation-1");
    }
}
