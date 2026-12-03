using System.Data;
using System.Text.Json;

using ArchLucid.ContextIngestion.Canonicalization;
using ArchLucid.ContextIngestion.Interfaces;
using ArchLucid.ContextIngestion.Mapping;
using ArchLucid.ContextIngestion.Models;
using ArchLucid.ContextIngestion.Services;
using ArchLucid.ContextIngestion.Summaries;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Persistence.Ports;
using ArchLucid.Contracts.Requests;
using ArchLucid.Contracts.Scoping;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SparseContextIngestionInputsTests
{
    [Fact]
    public void Mapper_skips_null_reference_rows_without_changing_valid_references()
    {
        ArchitectureRequest request = new()
        {
            SystemName = "demo",
            Documents =
            [
                null!,
                new() { Name = "spec.txt", ContentType = "text/plain", Content = "REQ: Handle retries" },
            ],
            InfrastructureDeclarations =
            [
                new() { Name = "abstract.json", Format = "json", Content = "[]" },
                null!,
            ],
        };

        ContextIngestionRequest mapped = ContextIngestionRequestMapper.FromArchitectureRequest(request);

        ContextDocumentReference document = Assert.Single(mapped.Documents);
        Assert.Equal("REQ: Handle retries", document.Content);
        Assert.Equal(ContextIngestionStableReferenceIds.ForDocument("spec.txt", "text/plain"), document.DocumentId);
        InfrastructureDeclarationReference declaration = Assert.Single(mapped.InfrastructureDeclarations);
        Assert.Equal("[]", declaration.Content);
        Assert.Equal(ContextIngestionStableReferenceIds.ForInfrastructureDeclaration("abstract.json", "json"),
            declaration.DeclarationId);
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 0)]
    public async Task Actor_metadata_ignores_absent_rows_and_preserves_canonical_input(
        bool includeValidActors, int expectedActors)
    {
        const string client = """
            {"label":"Client","kind":"Human","trustOrigin":"External","contract":"Sync","origin":"Asserted"}
            """;
        const string worker = """
            {"label":"Worker","kind":"Human","trustOrigin":"Internal","contract":"Sync","origin":"Asserted"}
            """;
        string sparse = includeValidActors ? $"[null,{worker},{client},null]" : "[null]";
        string equivalent = includeValidActors ? $"[{client},{worker}]" : "[]";

        PassThrough normalization = new();
        ContextIngestionService service = new(
            new DefaultConnectorPipelineOrchestrator([], new DefaultContextDeltaSummaryBuilder()),
            normalization,
            normalization,
            new NoPriorSnapshot());

        async Task<string> ActorsMetadataAsync(string actors)
        {
            ContextSnapshot snapshot = await service.IngestAsync(new ContextIngestionRequest
            {
                RunId = Guid.NewGuid(),
                ProjectId = "fixture",
                ActorsJson = actors,
            }, CancellationToken.None);

            return snapshot.SourceHashes[ContextScopeMetadataKeys.Actors];
        }

        string actual = await ActorsMetadataAsync(sparse);
        Assert.Equal(await ActorsMetadataAsync(equivalent), actual);
        using JsonDocument metadata = JsonDocument.Parse(actual);
        Assert.Equal(expectedActors, metadata.RootElement.GetArrayLength());
    }

    private sealed class PassThrough : ICanonicalEnricher, ICanonicalDeduplicator
    {
        public IReadOnlyList<CanonicalObject> Enrich(IEnumerable<CanonicalObject> items) => items.ToList();
        public IReadOnlyList<CanonicalObject> Deduplicate(IEnumerable<CanonicalObject> items) => items.ToList();
    }

    private sealed class NoPriorSnapshot : IContextSnapshotRepository
    {
        public Task<ContextSnapshot?> GetLatestAsync(string projectId, CancellationToken ct) =>
            Task.FromResult<ContextSnapshot?>(null);
        public Task<ContextSnapshot?> GetByIdAsync(ReadScopeTriple scope, Guid snapshotId, CancellationToken ct) =>
            throw new NotSupportedException();
        public Task SaveAsync(ContextSnapshot snapshot, CancellationToken ct,
            IDbConnection? connection = null, IDbTransaction? transaction = null) =>
            throw new NotSupportedException();
    }
}
