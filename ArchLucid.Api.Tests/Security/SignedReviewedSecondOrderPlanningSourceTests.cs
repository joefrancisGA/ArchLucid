using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Core.Scoping;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

using Xunit;

namespace ArchLucid.Api.Tests.Security;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SignedReviewedSecondOrderPlanningSourceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Valid_attestation_deserializes_review()
    {
        var directory = Directory.CreateTempSubdirectory("fnd149-reviewed-second-order-");
        using ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        HttpContextAccessor accessor = new();

        try
        {
            ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            Guid issuer = Guid.NewGuid();
            Guid subject = Guid.NewGuid();
            string actor = $"jwt:{issuer:D}:{subject:D}";
            accessor.HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new("tid", issuer.ToString("D")), new("oid", subject.ToString("D")), new("scp", "user_impersonation")],
                    "fixture")),
            };

            const string section = SignedReviewedSecondOrderPlanningSource.Section;
            string scoped = $"{section}:Scopes:{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}";
            IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                [section + ":Enabled"] = "true",
                [section + ":SpoolRoot"] = directory.FullName,
                [scoped + ":Enabled"] = "true",
                [scoped + ":KeyId"] = "fixture-key",
                [scoped + ":PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            }).Build();

            Guid snapshotId = Guid.NewGuid();
            SignedReviewedSecondOrderPlanningSource.WireReview wire = new(
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                snapshotId,
                Scenario(),
                Scenario(),
                new(["checkout", "shipping"], 0, true, true, true),
                [new(["shared-power"])]);
            SignedReviewedSecondOrderPlanningSource.Attestation proof = new(
                SignedReviewedSecondOrderPlanningSource.Purpose,
                1,
                Now.AddMinutes(-1),
                [actor],
                new(Now.AddMinutes(10), wire));
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(proof, SignedReviewedOperationalPlanSource.Wire);
            byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            string projectFolder = Path.Combine(directory.FullName, scope.TenantId.ToString("N"), scope.WorkspaceId.ToString("N"),
                scope.ProjectId.ToString("N"));
            Directory.CreateDirectory(projectFolder);
            File.WriteAllBytes(Path.Combine(projectFolder, scope.ProjectId.ToString("N") + SignedReviewedSecondOrderPlanningSource.Suffix),
                JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope("fixture-key", payload, signature)));

            SignedReviewedSecondOrderPlanningSource source = new(configuration, accessor, new Clock());
            var result = await source.ReadAsync(scope, CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(snapshotId, result!.Review.Scope.SnapshotId);
            Assert.Single(result.Review.Contingencies);
        }
        finally
        {
            accessor.HttpContext = null;
            directory.Delete(recursive: true);
        }

        static SignedReviewedSecondOrderPlanningSource.WireScenario Scenario() => new(
            [
                new("shared-power", "available", false, []),
                new("replica-a", "available", false, [["shared-power"]]),
                new("replica-b", "available", false, [["shared-power"]]),
                new("checkout", "available", true, [["replica-a", "replica-b"]]),
                new("shipping", "available", true, [["replica-b", "replica-a"]]),
            ],
            [],
            true);
    }

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}