using ArchLucid.AgentRuntime.Tests.Support;
using ArchLucid.AgentRuntime.Prompts;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using ArchLucid.Contracts.Persistence.TechnologyLedger;
using ArchLucid.Persistence.Data.Repositories;

using Moq;

namespace ArchLucid.AgentRuntime.Tests;

/// <summary>
///     Tests for Topology Agent Handler.
/// </summary>
[Trait("Suite", "Core")]
public sealed class TopologyAgentHandlerTests
{
    [SkippableFact]
    public async Task ExecuteAsync_ShouldReturnParsedTopologyAgentResult()
    {
        const string runId = AgentHandlerTestRunIds.Run001;

        const string json = """
                            {
                              "resultId": "RES-TOPO-001",
                              "taskId": "TASK-TOPO-001",
                              "runId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                              "agentType": "Topology",
                              "claims": [
                                "Use App Service for the API.",
                                "Use Azure AI Search for retrieval."
                              ],
                              "evidenceRefs": [
                                "request",
                                "catalog:azure-ai-search"
                              ],
                              "confidence": 0.91,
                              "findings": [
                                {
                                  "findingId": "FIND-001",
                                  "sourceAgent": "Topology",
                                  "severity": "Info",
                                  "enforcementTier": "Advisory",
                                  "category": "Topology",
                                  "message": "Managed Azure services fit the MVP.",
                                  "evidenceRefs": [ "request" ]
                                }
                              ],
                              "proposedChanges": {
                                "proposalId": "PROP-TOPO-001",
                                "sourceAgent": "Topology",
                                "addedServices": [
                                  {
                                    "serviceId": "svc-api",
                                    "serviceName": "rag-api",
                                    "serviceType": "Api",
                                    "runtimePlatform": "AppService",
                                    "purpose": "Primary API"
                                  },
                                  {
                                    "serviceId": "svc-search",
                                    "serviceName": "rag-search",
                                    "serviceType": "SearchService",
                                    "runtimePlatform": "AzureAiSearch",
                                    "purpose": "Retrieval layer"
                                  }
                                ],
                                "addedDatastores": [
                                  {
                                    "datastoreId": "ds-metadata",
                                    "datastoreName": "rag-metadata",
                                    "datastoreType": "Sql",
                                    "runtimePlatform": "SqlServer",
                                    "purpose": "Metadata storage",
                                    "privateEndpointRequired": false,
                                    "encryptionAtRestRequired": true
                                  }
                                ],
                                "addedRelationships": [
                                  {
                                    "relationshipId": "REL-001",
                                    "sourceId": "svc-api",
                                    "targetId": "svc-search",
                                    "relationshipType": "Calls",
                                    "description": "API queries search"
                                  }
                                ],
                                "requiredControls": [],
                                "warnings": [
                                  "Simple topology selected."
                                ]
                              },
                              "createdUtc": "2026-03-15T14:00:00Z"
                            }
                            """;

        StubAgentCompletionClient completionClient = new(json);
        AgentResultParser parser = new();
        NoOpTraceRecorder traceRecorder = new();
        IAgentSystemPromptCatalog catalog = AgentPromptCatalogTestFactory.Create();
        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        TopologyAgentHandler handler = new(
            AgentTierCompletionRouterTestFactory.CreatePassThrough(completionClient),
            SchemaRemediationCompletionClientTestFactory.Create(completionClient),
            parser,
            traceRecorder,
            catalog,
            audit.Object,
            scopeProvider.Object,
            TopologyAgentHandlerTestFactory.CreateEmptyLedgerRepository(),
            ComplianceAgentHandlerTestDependencies.CreateEmptyRetrievalQueryService(),
            ComplianceAgentHandlerTestDependencies.CreatePolicyPackRetrievalAppender(scopeProvider.Object),
            ComplianceAgentHandlerTestDependencies.CreateNoOpGroundingTraceWriter(),
            ComplianceAgentHandlerTestDependencies.CreateGroundedReviewRetrievalOptionsMonitor(),
            AgentSchemaRemediationOptionsMonitorTestFactory.Create(),
            ComplianceAgentHandlerTestDependencies.CreateTopologyNullLogger());

        ArchitectureRequest request = new()
        {
            RequestId = "REQ-001",
            SystemName = "EnterpriseRag",
            Description = "Design a secure Azure RAG system.",
            Environment = "prod",
            CloudProvider = CloudProvider.Azure
        };

        AgentTask task = new()
        {
            TaskId = "TASK-TOPO-001",
            RunId = runId,
            AgentType = AgentType.Topology,
            Objective = "Produce a topology proposal."
        };

        AgentEvidencePackage evidence = new()
        {
            RunId = runId,
            RequestId = request.RequestId,
            SystemName = request.SystemName,
            Environment = request.Environment,
            CloudProvider = request.CloudProvider.ToString(),
            Request = new RequestEvidence
            {
                Description = request.Description,
                Constraints = request.Constraints.ToList(),
                RequiredCapabilities = request.RequiredCapabilities.ToList(),
                Assumptions = request.Assumptions.ToList()
            }
        };

        AgentResult result = await handler.ExecuteAsync(runId, request, evidence, task);

        result.AgentType.Should().Be(AgentType.Topology);
        result.RunId.Should().Be(runId);
        result.TaskId.Should().Be("TASK-TOPO-001");
        result.ProposedChanges.Should().NotBeNull();
        result.ProposedChanges!.AddedServices.Should().Contain(s => s.ServiceName == "rag-api");
        result.ProposedChanges.AddedServices.Should().Contain(s => s.ServiceName == "rag-search");
        result.ProposedChanges.AddedDatastores.Should().Contain(d => d.DatastoreName == "rag-metadata");
    }

    [SkippableFact]
    public async Task ExecuteAsync_appends_technology_ledger_section_when_repository_returns_rows()
    {
        const string runId = AgentHandlerTestRunIds.Run001;
        StubAgentCompletionClient completionClient = new("""{"resultId":"r1","taskId":"TASK-TOPO-LEDGER","runId":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","agentType":"Topology","claims":[],"evidenceRefs":[],"confidence":0.5,"findings":[],"proposedChanges":{"proposalId":"p1","sourceAgent":"Topology","addedServices":[],"addedDatastores":[],"addedRelationships":[],"requiredControls":[],"warnings":[]},"createdUtc":"2026-03-15T14:00:00Z"}""");
        ListCapturingAgentExecutionTraceRecorder traceRecorder = new();
        IAgentSystemPromptCatalog catalog = AgentPromptCatalogTestFactory.Create();
        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        Mock<IScopeContextProvider> scopeProvider = new();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(scope);
        Mock<ITechnologyLedgerRepository> ledgerRepository = new();
        ledgerRepository.Setup(r => r.GetByRunIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync([
            new TechnologyLedgerEntry { RunId = runId, Role = TechnologyLedgerRole.CloudPlatform, TechnologyName = "Microsoft Azure", ProviderFamily = CloudProvider.Azure, Status = TechnologyLedgerStatus.Chosen, Source = TechnologyLedgerSource.User, CreatedUtc = DateTime.UtcNow, UpdatedUtc = DateTime.UtcNow },
        ]);
        TopologyAgentHandler handler = new(
            AgentTierCompletionRouterTestFactory.CreatePassThrough(completionClient),
            SchemaRemediationCompletionClientTestFactory.Create(completionClient),
            new AgentResultParser(),
            traceRecorder,
            catalog,
            audit.Object,
            scopeProvider.Object,
            ledgerRepository.Object,
            ComplianceAgentHandlerTestDependencies.CreateEmptyRetrievalQueryService(),
            ComplianceAgentHandlerTestDependencies.CreatePolicyPackRetrievalAppender(scopeProvider.Object),
            ComplianceAgentHandlerTestDependencies.CreateNoOpGroundingTraceWriter(),
            ComplianceAgentHandlerTestDependencies.CreateGroundedReviewRetrievalOptionsMonitor(),
            AgentSchemaRemediationOptionsMonitorTestFactory.Create(),
            ComplianceAgentHandlerTestDependencies.CreateTopologyNullLogger());
        ArchitectureRequest request = new() { RequestId = "REQ-LEDGER", SystemName = "EnterpriseRag", Description = "Design a secure Azure RAG system.", Environment = "prod", CloudProvider = CloudProvider.Azure };
        AgentTask task = new() { TaskId = "TASK-TOPO-LEDGER", RunId = runId, AgentType = AgentType.Topology, Objective = "Produce a topology proposal." };
        AgentEvidencePackage evidence = new() { RunId = runId, RequestId = request.RequestId, SystemName = request.SystemName, Environment = request.Environment, CloudProvider = request.CloudProvider.ToString(), Request = new RequestEvidence { Description = request.Description } };
        await handler.ExecuteAsync(runId, request, evidence, task);
        traceRecorder.Calls[^1].UserPrompt.Should().Contain("Technology Ledger (canonical baseline for this run):");
        traceRecorder.Calls[^1].UserPrompt.Should().Contain("CloudPlatform");
    }
}
