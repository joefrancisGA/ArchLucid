using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Api.Tests.Security;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SignedRemediationTimingAdvisoryReaderTests
{
    private const string Recommendation = "Apply the reviewed change in the approved window.";
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 22, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Disposable_rehearsal_restores_original_bytes_and_expiry_holds_only_readiness()
    {
        using Fixture fixture = new();
        var rehearsal = await fixture.RehearseAsync();
        fixture.Publish(rehearsal);

        var current = await fixture.ReadAsync();
        Assert.Equal("Open", current.Window);
        Assert.Equal("Current", current.Rollback);
        Assert.True(current.TimingAndRollbackReady);
        Assert.Equal(Recommendation, current.Recommendation);

        fixture.Clock.UtcNow = rehearsal.ExpiresAt;
        var expired = await fixture.ReadAsync();
        Assert.Equal("Open", expired.Window);
        Assert.Equal("Expired", expired.Rollback);
        Assert.False(expired.TimingAndRollbackReady);
        Assert.Equal(current.Recommendation, expired.Recommendation);
    }

    [Theory]
    [InlineData("wrong-target")]
    [InlineData("wrong-pattern")]
    [InlineData("wrong-project")]
    [InlineData("wrong-instance")]
    [InlineData("no-restoration")]
    [InlineData("no-change")]
    [InlineData("wrong-purpose")]
    [InlineData("future")]
    [InlineData("tampered-signature")]
    [InlineData("shared-signing-key")]
    [InlineData("no-record")]
    public async Task Missing_invalid_or_borrowed_evidence_cannot_make_the_advisory_ready(string variant)
    {
        using Fixture fixture = new();
        var valid = await fixture.RehearseAsync();
        var evidence = variant switch
        {
            "wrong-target" => valid with { TargetId = Guid.NewGuid() },
            "wrong-pattern" => valid with { PatternVersionId = Guid.NewGuid() },
            "wrong-project" => valid with { ProjectId = Guid.NewGuid() },
            "wrong-instance" => valid with { InstanceId = Guid.NewGuid() },
            "no-restoration" => valid with { RestoredSha256 = valid.ChangedSha256 },
            "no-change" => valid with { ChangedSha256 = valid.BaselineSha256 },
            "wrong-purpose" => valid with { Purpose = "archlucid.operational-continuity-scenario" },
            "future" => valid with { IssuedAt = Now.AddMinutes(1) },
            _ => valid,
        };
        if (variant == "shared-signing-key")
            fixture.Configuration["InfraEvidence:ReviewedOperationalPlans:" + fixture.ScopeKey + ":PublicKeyBase64"] = fixture.PublicKey;
        if (variant != "no-record")
            fixture.Publish(evidence, variant == "tampered-signature");

        var result = await fixture.ReadAsync();
        Assert.Equal("Unverified", result.Rollback);
        Assert.False(result.TimingAndRollbackReady);
        Assert.Equal(Recommendation, result.Recommendation);
    }

    [Fact]
    public async Task Rehearsal_does_not_substitute_for_a_separately_approved_window()
    {
        using Fixture fixture = new();
        fixture.Publish((await fixture.RehearseAsync()) with { ApprovedWindow = null });

        var result = await fixture.ReadAsync();
        Assert.Equal("Current", result.Rollback);
        Assert.Equal("Unverified", result.Window);
        Assert.False(result.TimingAndRollbackReady);
        Assert.Equal(Recommendation, result.Recommendation);
    }

    internal sealed class Fixture : IDisposable
    {
        private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("rollback-rehearsal-");
        private readonly ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        private readonly ProjectScopeKey project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        private readonly Guid instance = Guid.NewGuid();
        private readonly Guid target = Guid.NewGuid();
        private readonly Guid pattern = Guid.NewGuid();
        private readonly string receiptPath;
        private readonly SignedRemediationTimingAdvisoryReader reader;
        internal TestClock Clock { get; } = new();
        internal IConfiguration Configuration { get; }
        internal ProjectScopeKey Project => project;
        internal SignedRemediationTimingAdvisoryReader Reader => reader;
        internal string ScopeKey => $"Scopes:{project.TenantId:N}:{project.WorkspaceId:N}:{project.ProjectId:N}";
        internal string PublicKey => Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo());

        internal Fixture()
        {
            string section = SignedRemediationTimingAdvisoryReader.Section;
            Configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                [section + ":Enabled"] = "true",
                [section + ":SpoolRoot"] = root.FullName,
                [section + ":" + ScopeKey + ":Enabled"] = "true",
                [section + ":" + ScopeKey + ":KeyId"] = "disposable-rehearsal",
                [section + ":" + ScopeKey + ":PublicKeyBase64"] = PublicKey,
            }).Build();
            string directory = Path.Combine(root.FullName, project.TenantId.ToString("N"), project.WorkspaceId.ToString("N"),
                project.ProjectId.ToString("N"));
            Directory.CreateDirectory(directory);
            receiptPath = Path.Combine(directory, instance.ToString("N") + SignedRemediationTimingAdvisoryReader.FileSuffix);
            reader = new(Configuration, Clock);
        }

        internal async Task<ArchLucid.Application.InfraEvidence.RemediationInstances.RemediationTimingAdvisory> ReadAsync()
        {
            var advisory = await reader.ReadAsync(project, instance, target, pattern, Recommendation, CancellationToken.None);
            Assert.NotNull(advisory);
            return Assert.IsAssignableFrom<ArchLucid.Application.InfraEvidence.RemediationInstances.RemediationTimingAdvisory>(advisory);
        }

        internal async Task<RemediationRollbackRehearsal> RehearseAsync()
        {
            string resource = Path.Combine(root.FullName, "disposable-setting.txt");
            await File.WriteAllBytesAsync(resource, Encoding.UTF8.GetBytes("baseline"));
            byte[] original = await File.ReadAllBytesAsync(resource);
            string baseline = Digest(original);
            await File.WriteAllBytesAsync(resource, Encoding.UTF8.GetBytes("candidate"));
            string changed = Digest(await File.ReadAllBytesAsync(resource));
            Assert.NotEqual(baseline, changed);
            await File.WriteAllBytesAsync(resource, original);
            string restored = Digest(await File.ReadAllBytesAsync(resource));
            Assert.Equal(baseline, restored);
            return new(SignedRemediationTimingAdvisoryReader.Purpose, 1, project.TenantId, project.WorkspaceId,
                project.ProjectId, instance, target, pattern, Guid.NewGuid(), Now.AddMinutes(-1), Now.AddMinutes(-2),
                Now.AddMinutes(5), baseline, changed, restored, new(Guid.NewGuid(), Now.AddMinutes(-1), Now.AddHours(1)));
        }

        internal void Publish(RemediationRollbackRehearsal rehearsal, bool tamper = false)
        {
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(rehearsal);
            byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            if (tamper)
                signature[0] ^= 1;
            File.WriteAllBytes(receiptPath, JsonSerializer.SerializeToUtf8Bytes(
                new OperationalRouteEvidenceEnvelope("disposable-rehearsal", payload, signature)));
        }

        private static string Digest(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

        public void Dispose()
        {
            signer.Dispose();
            root.Delete(recursive: true);
        }
    }

    internal sealed class TestClock : TimeProvider
    {
        internal DateTimeOffset UtcNow { get; set; } = Now;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
