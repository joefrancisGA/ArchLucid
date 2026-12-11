using ArchLucid.AgentRuntime.Prompts;
using ArchLucid.AgentRuntime.Tests.Support;
using ArchLucid.AgentRuntime.Tests.TestSupport;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Coordination;
using ArchLucid.Capabilities.Cost;
using CapabilitiesCostAgentHandler = ArchLucid.Capabilities.Cost.CostAgentHandler;
using ArchLucid.ContextIngestion.Models;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Merge;
using ArchLucid.Decisioning.Validation;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Application.Runs.Orchestration;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.AgentRuntime.Tests;

/// <summary>
///     Tests for Real Runtime Mixed Mode.
/// </summary>
[Trait("Category", "Integration")]
[Trait("Category", "Slow")]
public sealed class RealRuntimeMixedModeTests
{
    [SkippableFact]
    public async Task RealTopologyAndCompliance_WithDeterministicCost_ShouldProduceManifest()
    {
        const string runId = AgentHandlerTestRunIds.Run001;

        const string topologyJson = """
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
                                          "findingId": "FIND-TOPO-001",
                                          "sourceAgent": "Topology",
                                          "severity": "Info",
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

        const string complianceJson = """
                                      {
                                        "resultId": "RES-COMP-001",
                                        "taskId": "TASK-COMP-001",
                                        "runId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                                        "agentType": "Compliance",
                                        "claims": [
                                          "Managed identity is required.",
                                          "Private endpoints are required."
                                        ],
                                        "evidenceRefs": [
                                          "policy-pack:enterprise-default"
                                        ],
                                        "confidence": 0.95,
                                        "findings": [
                                          {
                                            "findingId": "FIND-COMP-001",
                                            "sourceAgent": "Compliance",
                                            "severity": "Error",
                                            "category": "Compliance",
                                            "message": "ManagedIdentityRequired",
                                            "evidenceRefs": [ "policy-pack:enterprise-default" ]
                                          }
                                        ],
                                        "proposedChanges": {
                                          "proposalId": "PROP-COMP-001",
                                          "sourceAgent": "Compliance",
                                          "addedServices": [],
                                          "addedDatastores": [],
                                          "addedRelationships": [],
                                          "requiredControls": [
                                            "Managed Identity",
                                            "Private Endpoints",
                                            "Key Vault"
                                          ],
                                          "warnings": [
                                            "Public access should require exception review."
                                          ]
                                        },
                                        "createdUtc": "2026-03-15T14:00:00Z"
                                      }
                                      """;

        const string criticJson = """
                                  {
                                    "resultId": "RES-CRITIC-001",
                                    "taskId": "TASK-CRITIC-001",
                                    "runId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                                    "agentType": "Critic",
                                    "claims": [
                                      "Observability should be explicit."
                                    ],
                                    "evidenceRefs": [
                                      "critic-checklist"
                                    ],
                                    "confidence": 0.83,
                                    "findings": [
                                      {
                                        "findingId": "FIND-CRITIC-001",
                                        "sourceAgent": "Critic",
                                        "severity": "Warning",
                                        "category": "Critic",
                                        "message": "ObservabilityUnderSpecified",
                                        "evidenceRefs": [ "critic-checklist" ]
                                      }
                                    ],
                                    "proposedChanges": {
                                      "proposalId": "PROP-CRITIC-001",
                                      "sourceAgent": "Critic",
                                      "addedServices": [],
                                      "addedDatastores": [],
                                      "addedRelationships": [],
                                      "requiredControls": [
                                        "Diagnostic Logging"
                                      ],
                                      "warnings": [
                                        "Add operational diagnostics before production."
                                      ]
                                    },
                                    "createdUtc": "2026-03-15T14:10:00Z"
                                  }
                                  """;

        AgentResultParser parser = new();
        NoOpTraceRecorder traceRecorder = new();

        IAgentSystemPromptCatalog promptCatalog = AgentPromptCatalogTestFactory.Create();

        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        IOptionsMonitor<AgentSchemaRemediationOptions> schemaRemediation =
            AgentSchemaRemediationOptionsMonitorTestFactory.Create();

        TopologyAgentHandler topologyHandler = new(
            AgentTierCompletionRouterTestFactory.CreatePassThrough(new StubAgentCompletionClient(topologyJson)),
            SchemaRemediationCompletionClientTestFactory.Create(new StubAgentCompletionClient(topologyJson)),
            parser,
            traceRecorder,
            promptCatalog,
            audit.Object,
            scopeProvider.Object,
            TopologyAgentHandlerTestFactory.CreateEmptyLedgerRepository(),
            ComplianceAgentHandlerTestDependencies.CreateEmptyRetrievalQueryService(),
            ComplianceAgentHandlerTestDependencies.CreatePolicyPackRetrievalAppender(scopeProvider.Object),
            ComplianceAgentHandlerTestDependencies.CreateNoOpGroundingTraceWriter(),
            ComplianceAgentHandlerTestDependencies.CreateGroundedReviewRetrievalOptionsMonitor(),
            schemaRemediation,
            ComplianceAgentHandlerTestDependencies.CreateTopologyNullLogger());

        ComplianceAgentHandler complianceHandler = new(
            AgentTierCompletionRouterTestFactory.CreatePassThrough(new StubAgentCompletionClient(complianceJson)),
            SchemaRemediationCompletionClientTestFactory.Create(new StubAgentCompletionClient(complianceJson)),
            parser,
            traceRecorder,
            promptCatalog,
            audit.Object,
            scopeProvider.Object,
            TopologyAgentHandlerTestFactory.CreateEmptyLedgerRepository(),
            ComplianceAgentHandlerTestDependencies.CreatePolicyPackRetrievalAppender(scopeProvider.Object),
            schemaRemediation,
            ComplianceAgentHandlerTestDependencies.CreateNullLogger());

        CapabilitiesCostAgentHandler costHandler = new();

        CriticAgentHandler criticHandler = new(
            AgentTierCompletionRouterTestFactory.CreatePassThrough(new StubAgentCompletionClient(criticJson)),
            SchemaRemediationCompletionClientTestFactory.Create(new StubAgentCompletionClient(criticJson)),
            parser,
            traceRecorder,
            promptCatalog,
            audit.Object,
            scopeProvider.Object,
            TopologyAgentHandlerTestFactory.CreateEmptyLedgerRepository(),
            schemaRemediation,
            DeterministicInsightDensityGate.CreateDefault(),
            NoOpInsightDensityLlmJudge.Instance);

        IOptions<AgentExecutionResilienceOptions> resilience = Options.Create(
            new AgentExecutionResilienceOptions { MaxConcurrentHandlers = 0, PerHandlerTimeoutSeconds = 0 });

        RealAgentExecutor executor = new(
            [
                topologyHandler,
                complianceHandler,
                costHandler,
                criticHandler
            ],
            NullLogger<RealAgentExecutor>.Instance,
            new MixedModePromptMonitor(new AgentPromptCatalogOptions()),
            new FixedScopeProviderForMixedMode(),
            new AgentHandlerConcurrencyGate(resilience),
            resilience,
            Options.Create(new StagedCriticAgentOptions()),
            Options.Create(new AgentOutputQualityGateOptions()),
            new NoOpPromptRedactor(),
            new FixedValueOptionsMonitor<ArchLucidLlmOptions>(new ArchLucidLlmOptions()),
            new InMemoryAgentResultRepository(new InMemoryAgentResultEnrichmentRepository()),
            new NoOpAgentExecutionTraceRecorder(),
            TopologyAgentHandlerTestFactory.CreateEmptyLedgerRepository(),
            RealAgentExecutorTestHosting.DevelopmentEnvironment,
            RealAgentExecutorTestHosting.EmptyConfiguration,
            new FixedValueOptionsMonitor<AgentExecutionOptions>(new AgentExecutionOptions { Mode = "Real" }));

        ArchitectureRequest request = new()
        {
            RequestId = "REQ-001",
            SystemName = "EnterpriseRag",
            Description = "Design a secure Azure RAG system.",
            Environment = "prod",
            CloudProvider = CloudProvider.Azure,
            Constraints =
            [
                "Private endpoints required",
                "Use managed identity"
            ],
            RequiredCapabilities =
            [
                "Azure AI Search",
                "SQL",
                "Managed Identity",
                "Private Networking"
            ]
        };

        Mock<IRunRepository> runRepo = new();
        runRepo.Setup(r => r.GetByIdAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RunRecord?)null);

        ArchitectureRunAuthorityCoordination coordinator = AuthorityCoordinationTestFactory.Create(
            new FakeAuthorityRunOrchestratorForRuntimeTests(),
            runRepo.Object,
            scopeProvider.Object);

        CoordinationResult coordination = await coordinator.CreateRunAsync(request);

        // Force known IDs used in stub payloads
        AgentTask topologyTask = coordination.Tasks.Single(t => t.AgentType == AgentType.Topology);
        topologyTask.TaskId = "TASK-TOPO-001";

        AgentTask complianceTask = coordination.Tasks.Single(t => t.AgentType == AgentType.Compliance);
        complianceTask.TaskId = "TASK-COMP-001";

        AgentTask costTask = coordination.Tasks.Single(t => t.AgentType == AgentType.Cost);
        costTask.TaskId = "TASK-COST-001";

        AgentTask criticTask = coordination.Tasks.Single(t => t.AgentType == AgentType.Critic);
        criticTask.TaskId = "TASK-CRITIC-001";
        criticTask.RunId = runId;

        foreach (AgentTask task in coordination.Tasks)

            task.RunId = runId;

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

        IReadOnlyList<AgentResult> results =
            await executor.ExecuteAsync(runId, request, evidence, coordination.Tasks);

        SchemaValidationService validationService = new(
            NullLogger<SchemaValidationService>.Instance,
            Options.Create(new SchemaValidationOptions()));

        DecisionEngineService engine = new(validationService);
        DecisionMergeResult merge = engine.MergeResults(
            runId,
            request,
            "v1",
            results,
            [],
            []);

        merge.Success.Should().BeTrue();
        merge.Manifest.Services.Should().Contain(s => s.ServiceName == "rag-api");
        merge.Manifest.Services.Should().Contain(s => s.ServiceName == "rag-search");
        merge.Manifest.Datastores.Should().Contain(d => d.DatastoreName == "rag-metadata");
        merge.Manifest.Governance.RequiredControls.Should().Contain("Managed Identity");
        merge.Manifest.Governance.RequiredControls.Should().Contain("Private Endpoints");
        merge.Manifest.Governance.RequiredControls.Should().Contain("Diagnostic Logging");
    }

    private sealed class FixedScopeProviderForMixedMode : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope()
        {
            return new ScopeContext
            {
                TenantId = ScopeIds.DefaultTenant,
                WorkspaceId = ScopeIds.DefaultWorkspace,
                ProjectId = ScopeIds.DefaultProject
            };
        }
    }

    private sealed class MixedModePromptMonitor(AgentPromptCatalogOptions value)
        : IOptionsMonitor<AgentPromptCatalogOptions>
    {
        public AgentPromptCatalogOptions CurrentValue
        {
            get;
        } = value;

        public AgentPromptCatalogOptions Get(string? name)
        {
            return CurrentValue;
        }

        public IDisposable? OnChange(Action<AgentPromptCatalogOptions, string?> listener)
        {
            return null;
        }
    }

    private sealed class FakeAuthorityRunOrchestratorForRuntimeTests : IAuthorityRunOrchestrator
    {
        public Task<RunRecord> ExecuteAsync(
            ContextIngestionRequest request,
            CancellationToken cancellationToken = default,
            string? evidenceBundleIdForDeferredWork = null,
            ArchLucid.Core.Transactions.IArchLucidUnitOfWork? enlistUnitOfWork = null)
        {
            _ = cancellationToken;
            _ = evidenceBundleIdForDeferredWork;
            _ = enlistUnitOfWork;
            Guid runId = Guid.NewGuid();
            return Task.FromResult(new RunRecord
            {
                RunId = runId,
                ProjectId = request.ProjectId,
                Description = request.Description,
                CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                ContextSnapshotId = Guid.NewGuid(),
                GraphSnapshotId = Guid.NewGuid(),
                FindingsSnapshotId = Guid.NewGuid(),
                GoldenManifestId = Guid.NewGuid(),
                DecisionTraceId = Guid.NewGuid(),
                ArtifactBundleId = Guid.NewGuid()
            });
        }

        /// <inheritdoc />
        public Task<RunRecord> CompleteQueuedAuthorityPipelineAsync(
            ContextIngestionRequest request,
            CancellationToken cancellationToken = default)
        {
            _ = cancellationToken;
            return Task.FromResult(new RunRecord
            {
                RunId = request.RunId,
                ProjectId = request.ProjectId,
                Description = request.Description,
                CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                ContextSnapshotId = Guid.NewGuid(),
                GraphSnapshotId = Guid.NewGuid(),
                FindingsSnapshotId = Guid.NewGuid(),
                GoldenManifestId = Guid.NewGuid(),
                DecisionTraceId = Guid.NewGuid(),
                ArtifactBundleId = Guid.NewGuid()
            });
        }
    }
}
