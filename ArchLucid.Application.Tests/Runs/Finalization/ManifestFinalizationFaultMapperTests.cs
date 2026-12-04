using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Core.Runs.Finalization;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Runs.Finalization;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ManifestFinalizationFaultMapperTests
{
    [Fact]
    public void ToApplicationException_50001_maps_to_RunNotFoundException()
    {
        Guid runId = Guid.NewGuid();

        Exception mapped = ManifestFinalizationFaultMapper.ToApplicationException(
            new ManifestFinalizationFaultException(
                ManifestFinalizationFaultKind.RunNotFoundOrScope,
                runId,
                "missing"));

        mapped.Should().BeOfType<RunNotFoundException>();
    }

    [Fact]
    public void ToApplicationException_50002_maps_to_ConflictException()
    {
        Guid runId = Guid.NewGuid();

        Exception mapped = ManifestFinalizationFaultMapper.ToApplicationException(
            new ManifestFinalizationFaultException(
                ManifestFinalizationFaultKind.CommittedDifferentManifest,
                runId,
                "conflict"));

        mapped.Should().BeOfType<ConflictException>();
    }

    [Fact]
    public void ToApplicationException_50004_maps_to_InvalidOperationException()
    {
        Guid runId = Guid.NewGuid();

        Exception mapped = ManifestFinalizationFaultMapper.ToApplicationException(
            new ManifestFinalizationFaultException(
                ManifestFinalizationFaultKind.FindingsMismatch,
                runId,
                "findings mismatch"));

        mapped.Should().BeOfType<InvalidOperationException>();
    }

    [Fact]
    public void ToApplicationException_maps_finalize_concurrency_loss_to_conflict()
    {
        const string message = "The finalization record was modified by another writer.";
        var fault = new ManifestFinalizationFaultException(
            ManifestFinalizationFaultKind.ConcurrencyConflict,
            Guid.Parse("11111111-2222-3333-4444-555555555555"),
            message);

        Exception mapped = ManifestFinalizationFaultMapper.ToApplicationException(fault);

        mapped.Should().BeOfType<ConflictException>();
        mapped.Message.Should().Be(message);
    }
}
