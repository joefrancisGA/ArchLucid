using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.Replay.Historical;
using ArchLucid.Application.Replay.Historical.Assurance;
using ArchLucid.Application.Replay.Historical.Execution;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;

using Moq;

namespace ArchLucid.Application.Tests.Replay;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class PersistedHistoricalReplayAssuranceTests
{
    private const string Observations = "independent-observations";
    private const string Typed = "typed";

    [SkippableTheory]
    [InlineData("intact", RecordedReplayOutcome.ReproducedWithinScope, HistoricalClaimVerdict.Refuted, 1)]
    [InlineData("missing", RecordedReplayOutcome.Partial, HistoricalClaimVerdict.Refuted, 0)]
    [InlineData("tampered", RecordedReplayOutcome.ReproducedWithinScope, HistoricalClaimVerdict.Indeterminate, 1)]
    public Task Persisted_ArchLucid_artifacts_preserve_independent_verdict_and_fail_closed_on_drift(
        string variation, RecordedReplayOutcome expectedReplay, HistoricalClaimVerdict expectedReview, int expectedWorkerCalls) =>
        AssertPersistedAssuranceAsync(HistoricalReplayProduct.ArchLucid, variation, HistoricalReplayReadiness.Ready,
            expectedReplay, expectedReview, expectedWorkerCalls);

    [SkippableTheory]
    [InlineData("intact", HistoricalReplayReadiness.Ready, RecordedReplayOutcome.DriftDetected, HistoricalClaimVerdict.Refuted, 1)]
    [InlineData("missing", HistoricalReplayReadiness.Ready, RecordedReplayOutcome.Partial, HistoricalClaimVerdict.Refuted, 0)]
    [InlineData("tampered", HistoricalReplayReadiness.Partial, RecordedReplayOutcome.Partial, HistoricalClaimVerdict.Indeterminate, 0)]
    public Task Persisted_SecureNow_artifacts_preserve_independent_verdict_and_fail_closed_on_drift(
        string variation, HistoricalReplayReadiness expectedReconstruction, RecordedReplayOutcome expectedReplay,
        HistoricalClaimVerdict expectedReview, int expectedWorkerCalls) =>
        AssertPersistedAssuranceAsync(HistoricalReplayProduct.SecureNow, variation, expectedReconstruction,
            expectedReplay, expectedReview, expectedWorkerCalls);

    private static async Task AssertPersistedAssuranceAsync(HistoricalReplayProduct product, string variation,
        HistoricalReplayReadiness expectedReconstruction, RecordedReplayOutcome expectedReplay,
        HistoricalClaimVerdict expectedReview, int expectedWorkerCalls)
    {
        string? image = Environment.GetEnvironmentVariable("FND095_TEST_IMAGE");
        string? dll = Environment.GetEnvironmentVariable("FND095_TEST_WORKER_DLL");
        Skip.If(image is null && dll is null, "Requires the isolated historical worker or a local network namespace.");
        // The independent setting contradicts the sealed claim. Replay still reproduces that claim.
        var fixture = new RecordedHistoricalReplayTests.Fixture(product, image: image, reviewClaim: true,
            secureNowObservedSetting: "Disabled");
        bool isAuthority = product == HistoricalReplayProduct.ArchLucid;

        if (isAuthority)
            fixture.AddObservations("disabled");
        var sealedRun = fixture.Descriptor.Source.Run;
        var commitment = fixture.Trust.DescriptorSha256;
        var scopes = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        scopes.Setup(scope => scope.GetCurrentScope()).Returns(fixture.Ambient);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        CancellationToken ct = deadline.Token;
        var worker = new CountingWorker(image is not null ? new IsolatedRecordedReplayWorker()
            : new RecordedReplayWorkerIntegrationTests.NamespaceWorker(dll!));

        var directory = Directory.CreateTempSubdirectory("fnd097-persisted-");
        try
        {
            string root = directory.FullName;
            LocalFileArtifactBlobStore writer = new(root, scopes.Object);
            var sealedSlots = fixture.Descriptor.Artifacts
                .Select(pin => new HistoricalArtifactIdentity(sealedRun, pin.ArtifactId, pin.Role,
                    pin.Schema, pin.StageId, pin.AttemptId))
                .ToDictionary(identity => identity, Locator);
            // SecureNow has no model-stage typed input. Its expected stage output is needed for replay only.
            var replayOnly = Assert.Single(sealedSlots.Keys, identity => isAuthority
                ? identity.ArtifactId == Typed
                : identity.Role == HistoricalArtifactRole.StageOutput);
            // SecureNow's inventory is shared by reconstruction, replay and the independent oracle.
            var observed = Assert.Single(sealedSlots.Keys, identity => isAuthority
                ? identity.ArtifactId == Observations
                : identity.Role == HistoricalArtifactRole.SourceEvidence && identity.StageId is null);
            // The separately trusted descriptor commitment is not recomputed from the persisted files.
            string descriptor = JsonSerializer.Serialize(fixture.Descriptor);
            string descriptorSlot = $"{sealedRun.RunId:D}/descriptor.json";
            await writer.WriteAsync("catalog", descriptorSlot, descriptor, ct);

            foreach (var (identity, slot) in sealedSlots)
            {
                byte[] bytes = fixture.Bytes[identity.ArtifactId];

                if (variation == "missing" && identity == replayOnly)
                    continue;

                if (variation == "tampered" && identity == observed)
                {
                    // Retain an exact archived copy. The control must refuse to restore it over tampered primary bytes.
                    await writer.WriteAsync("archive", slot, Convert.ToBase64String(bytes), ct);
                    bytes = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes)
                        .Replace(isAuthority ? "\"disabled\"" : "\"Disabled\"",
                            isAuthority ? "\"enabled \"" : "\"Enabled \"", StringComparison.Ordinal));
                    Assert.Equal(fixture.Bytes[identity.ArtifactId].Length, bytes.Length);
                    Assert.False(bytes.SequenceEqual(fixture.Bytes[identity.ArtifactId]));
                }
                await writer.WriteAsync("primary", slot, Convert.ToBase64String(bytes), ct);
            }

            var foreignRun = new HistoricalRunIdentity(
                ProjectScopeKey.Create(sealedRun.TenantId, sealedRun.WorkspaceId, Guid.NewGuid()),
                sealedRun.Product, Guid.NewGuid(), sealedRun.SnapshotId, sealedRun.FindingId);
            var decoy = replayOnly with { Run = foreignRun };
            string decoyPayload = Convert.ToBase64String(fixture.Bytes[replayOnly.ArtifactId]);
            await writer.WriteAsync("primary", Locator(decoy), decoyPayload, ct);
            // No in-memory copy is available to either governed reader or the worker below.
            fixture.Bytes.Clear();
            var before = Fingerprints(root);

            LocalFileArtifactBlobStore reopened = new(root, scopes.Object);
            var descriptorUri = await reopened.TryGetExistingUriAsync("catalog", descriptorSlot, ct);
            Assert.NotNull(descriptorUri);
            string? retainedDescriptor = await reopened.ReadAsync(descriptorUri, ct);
            Assert.NotNull(retainedDescriptor);
            var rehydrated = JsonSerializer.Deserialize<HistoricalReplayDescriptor>(retainedDescriptor);
            Assert.NotNull(rehydrated);
            Assert.Equal(commitment, HistoricalReplayCompletenessService.DescriptorSha256(rehydrated));
            fixture.Descriptor = rehydrated;

            if (variation == "missing")
            {
                Assert.Null(await reopened.TryGetExistingUriAsync("primary", sealedSlots[replayOnly], ct));
                string? decoyUri = await reopened.TryGetExistingUriAsync("primary", Locator(decoy), ct);
                Assert.NotNull(decoyUri);
                Assert.Equal(decoyPayload, await reopened.ReadAsync(decoyUri, ct));
            }
            var primary = new PinnedDiskReader(reopened, sealedSlots, "primary");
            var archive = new PinnedDiskReader(reopened, sealedSlots, "archive");
            Assert.Equal(HistoricalArtifactAvailability.AccessDenied,
                (await primary.OpenReadAsync(decoy, ct))?.Availability);
            var reconstruction = fixture.GovernedReader(fixture.ReconstructionGrant, primary, archive);
            Assert.Equal(HistoricalArtifactAvailability.AccessDenied,
                (await reconstruction.OpenReadAsync(decoy, ct))?.Availability);

            if (variation == "tampered")
            {
                // Prove the archive copy is exact, then prove the governed path refuses it.
                var archiveUri = await reopened.TryGetExistingUriAsync("archive", sealedSlots[observed], ct);
                Assert.NotNull(archiveUri);
                string? archived = await reopened.ReadAsync(archiveUri, ct);
                Assert.NotNull(archived);
                byte[] archiveBytes = Convert.FromBase64String(archived);
                var observationPin = Assert.Single(rehydrated.Artifacts, pin => pin.ArtifactId == observed.ArtifactId);
                Assert.Equal(observationPin.Sha256, Convert.ToHexString(SHA256.HashData(archiveBytes)), ignoreCase: true);
                var result = await reconstruction.OpenReadAsync(observed, ct);
                Assert.Equal(HistoricalArtifactAvailability.Tampered, result?.Availability);
                Assert.Null(result?.Content);
            }
            var receipt = await fixture.Assurance(worker).AssessAsync(fixture.Trust, fixture.Descriptor,
                fixture.ReconstructionGrant, reconstruction, 0,
                new(fixture.Grant, fixture.GovernedReader(fixture.Grant, primary, archive)), ct);

            Assert.Equal(expectedReconstruction, receipt.Reconstruction!.Status);
            Assert.Equal(expectedReplay, receipt.Reproduction!.Outcome);
            Assert.Equal(expectedReview, receipt.IndependentReview!.Verdict);
            Assert.NotNull(receipt.AuditId);

            if (expectedReplay == RecordedReplayOutcome.DriftDetected)
            {
                Assert.NotNull(receipt.Drift);
                Assert.Equal("exposure-evidence", receipt.Drift.FirstDifference);
                Assert.True(receipt.Drift.FinalDiffers);
            }
            else
                Assert.Null(receipt.Drift);
            Assert.Equal(expectedWorkerCalls, worker.Calls);

            if (expectedReplay == RecordedReplayOutcome.Partial)
            {
                Assert.Equal("historical_artifacts_not_ready", receipt.Reproduction.Reason);
                Assert.Null(receipt.Reproduction.AuditId);
            }
            else
            {
                Assert.NotNull(receipt.Reproduction.AuditId);
                Assert.NotNull(receipt.Reproduction.Comparisons);
                Assert.NotEmpty(receipt.Reproduction.Comparisons);

                if (expectedReplay == RecordedReplayOutcome.DriftDetected)
                    Assert.Contains(receipt.Reproduction.Comparisons, result => !result.Matches);
                else
                    Assert.All(receipt.Reproduction.Comparisons, result => Assert.True(result.Matches));
            }

            if (variation == "missing")
            {
                Assert.NotEmpty(archive.Lookups);
                Assert.All(archive.Lookups, identity => Assert.Equal(replayOnly, identity));
            }
            else
            {
                Assert.Empty(archive.Lookups);
            }
            Assert.All(primary.Lookups, identity => Assert.Equal(sealedRun, identity.Run));
            Assert.Empty(fixture.Primary.Calls);
            Assert.Empty(fixture.Archive.Calls);
            Assert.Equal(commitment, HistoricalReplayCompletenessService.DescriptorSha256(fixture.Descriptor));
            Assert.Equal(descriptor, await reopened.ReadAsync(descriptorUri, ct));
            Assert.Equal(before, Fingerprints(root));

            string? output = Environment.GetEnvironmentVariable("FND097_ASSURANCE_EVIDENCE_DIR");

            if (!string.IsNullOrWhiteSpace(output))
            {
                Directory.CreateDirectory(output);
                await File.WriteAllTextAsync(Path.Combine(output, $"{product}-Persisted-{variation}.json"),
                    JsonSerializer.Serialize(new
                    {
                        product = product.ToString(), variation, reconstruction = receipt.Reconstruction.Status.ToString(),
                        reproduction = receipt.Reproduction.Outcome.ToString(),
                        verdict = receipt.IndependentReview.Verdict.ToString(), workerCalls = worker.Calls,
                        sealedFilesUnchanged = true, image,
                    }), ct);
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static string Locator(HistoricalArtifactIdentity identity) =>
        $"{identity.Run.WorkspaceId:D}/{identity.Run.ProjectId:D}/{identity.Run.RunId:D}/"
        + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity.ArtifactId)));

    private static string[] Fingerprints(string root) => [.. Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
        .Order(StringComparer.Ordinal).Select(path => Path.GetRelativePath(root, path)
            + ":" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))))];

    // Fixture-only translation from exact sealed role/schema/stage/attempt identity to a scoped persisted URI.
    // The actual governed reader still checks authorization, freshness, length, hash, and permitted restoration.
    private sealed class PinnedDiskReader(LocalFileArtifactBlobStore store,
        IReadOnlyDictionary<HistoricalArtifactIdentity, string> slots, string container) : IScopedHistoricalArtifactReader
    {
        internal List<HistoricalArtifactIdentity> Lookups { get; } = [];

        public async ValueTask<HistoricalArtifactRead?> OpenReadAsync(HistoricalArtifactIdentity identity, CancellationToken ct)
        {
            if (!slots.TryGetValue(identity, out string? slot))
                return new(identity, HistoricalArtifactAvailability.AccessDenied, null);
            Lookups.Add(identity);
            var uri = await store.TryGetExistingUriAsync(container, slot, ct);
            var payload = uri is null ? null : await store.ReadAsync(uri, ct);
            return payload is null ? null
                : new(identity, HistoricalArtifactAvailability.Exact,
                    new MemoryStream(Convert.FromBase64String(payload), writable: false));
        }
    }

    private sealed class CountingWorker(IRecordedReplayWorker worker) : IRecordedReplayWorker
    {
        internal int Calls { get; private set; }

        public Task<RecordedReplayWorkerOutput?> RunAsync(string imageId, RecordedReplayWorkerInput input, CancellationToken ct)
        {
            Calls++;
            return worker.RunAsync(imageId, input, ct);
        }
    }
}
