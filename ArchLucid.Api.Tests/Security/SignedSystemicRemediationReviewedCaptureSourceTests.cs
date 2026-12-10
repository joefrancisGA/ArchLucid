using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

using Xunit;

namespace ArchLucid.Api.Tests.Security;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SignedSystemicRemediationReviewedCaptureSourceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 15, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("exact", true)]
    [InlineData("bad-signature", false)]
    [InlineData("wrong-run", false)]
    [InlineData("wrong-purpose", false)]
    [InlineData("no-actor-grant", false)]
    public async Task Source_accepts_only_signed_capture_for_delegated_actor_and_run(
        string scenario, bool available)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("fnd143-systemic-capture-");
        using ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        HttpContextAccessor accessor = new();

        try
        {
            ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            Guid issuer = Guid.NewGuid();
            Guid subject = Guid.NewGuid();
            string actor = $"jwt:{issuer:D}:{subject:D}";
            string runId = Guid.NewGuid().ToString("D");

            accessor.HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim("tid", issuer.ToString("D")), new Claim("oid", subject.ToString("D")), new Claim("scp", "user_impersonation")],
                    "fixture")),
            };

            const string section = SignedSystemicRemediationReviewedCaptureSource.Section;
            string scoped = $"{section}:Scopes:{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}";
            IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                [section + ":Enabled"] = "true",
                [section + ":SpoolRoot"] = directory.FullName,
                [scoped + ":Enabled"] = "true",
                [scoped + ":KeyId"] = "fixture-key",
                [scoped + ":PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            }).Build();

            string proofRunId = scenario == "wrong-run" ? Guid.NewGuid().ToString("D") : runId;

            SystemicRemediationReviewedCaptureAttachment attachment = new()
            {
                RunId = proofRunId,
                RecommendedOptionId = "resource:fix",
                AttachmentDigestSha256 = new string('a', 64),
            };

            SignedSystemicRemediationReviewedCaptureSource.Attestation proof = new(
                scenario == "wrong-purpose" ? SignedReviewedOperationalPlanSource.Purpose : SignedSystemicRemediationReviewedCaptureSource.Purpose,
                1,
                Now,
                scenario == "no-actor-grant" ? [$"jwt:{issuer:D}:{Guid.NewGuid():D}"] : [actor],
                proofRunId,
                attachment);

            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(proof, SignedReviewedOperationalPlanSource.Wire);
            byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

            if (scenario == "bad-signature")
            {
                signature[0] ^= 1;
            }

            string projectPath = Path.Combine(
                directory.FullName,
                scope.TenantId.ToString("N"),
                scope.WorkspaceId.ToString("N"),
                scope.ProjectId.ToString("N"));
            Directory.CreateDirectory(projectPath);
            File.WriteAllBytes(
                Path.Combine(projectPath, scope.ProjectId.ToString("N") + SignedSystemicRemediationReviewedCaptureSource.Suffix),
                JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope("fixture-key", payload, signature)));

            SignedSystemicRemediationReviewedCaptureSource source = new(configuration, accessor);
            SystemicRemediationReviewedCaptureAttachment? result =
                await source.TryReadForRunAsync(scope, runId, CancellationToken.None);

            if (available)
            {
                Assert.NotNull(result);
                Assert.Equal(attachment.AttachmentDigestSha256, result!.AttachmentDigestSha256);
            }
            else
            {
                Assert.Null(result);
            }
        }
        finally
        {
            accessor.HttpContext = null;
            directory.Delete(recursive: true);
        }
    }
}