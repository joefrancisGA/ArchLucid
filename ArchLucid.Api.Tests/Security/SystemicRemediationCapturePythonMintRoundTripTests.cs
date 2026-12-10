using System.Diagnostics;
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

[Trait("Suite", "Fnd143")]
public sealed class SystemicRemediationCapturePythonMintRoundTripTests
{
    private static readonly DateTimeOffset IssuedAt = new(2026, 12, 9, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Python_minted_spool_is_readable_by_signed_source()
    {
        DirectoryInfo workspace = Directory.CreateTempSubdirectory("fnd143-python-mint-");
        HttpContextAccessor accessor = new();

        try
        {
            using ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            Guid issuer = Guid.NewGuid();
            Guid subject = Guid.NewGuid();
            string actor = $"jwt:{issuer:D}:{subject:D}";
            string runId = Guid.NewGuid().ToString("D");

            string pemPath = Path.Combine(workspace.FullName, "signer.pem");
            await File.WriteAllTextAsync(pemPath, ToPemPkcs8PrivateKey(signer));

            string attachmentPath = Path.Combine(workspace.FullName, "attachment.json");
            SystemicRemediationReviewedCaptureAttachment expected = new()
            {
                RunId = runId,
                RecommendedOptionId = "resource:fix-a",
                AttachmentDigestSha256 = new string('c', 64),
            };

            await File.WriteAllTextAsync(
                attachmentPath,
                JsonSerializer.Serialize(
                    new
                    {
                        runId,
                        recommendedOptionId = expected.RecommendedOptionId,
                        attachmentDigestSha256 = expected.AttachmentDigestSha256,
                    }));

            string spoolRoot = Path.Combine(workspace.FullName, "spool");
            string mintScript = Path.Combine(RepoRoot(), "scripts/assurance/mint_systemic_remediation_reviewed_capture_spool.py");

            ProcessStartInfo startInfo = new()
            {
                FileName = "python3",
                WorkingDirectory = RepoRoot(),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };

            startInfo.ArgumentList.Add(mintScript);
            startInfo.ArgumentList.Add("--spool-root");
            startInfo.ArgumentList.Add(spoolRoot);
            startInfo.ArgumentList.Add("--tenant-id");
            startInfo.ArgumentList.Add(scope.TenantId.ToString("D"));
            startInfo.ArgumentList.Add("--workspace-id");
            startInfo.ArgumentList.Add(scope.WorkspaceId.ToString("D"));
            startInfo.ArgumentList.Add("--project-id");
            startInfo.ArgumentList.Add(scope.ProjectId.ToString("D"));
            startInfo.ArgumentList.Add("--run-id");
            startInfo.ArgumentList.Add(runId);
            startInfo.ArgumentList.Add("--key-id");
            startInfo.ArgumentList.Add("custodian-ci-key");
            startInfo.ArgumentList.Add("--private-key-pem");
            startInfo.ArgumentList.Add(pemPath);
            startInfo.ArgumentList.Add("--actor-key");
            startInfo.ArgumentList.Add(actor);
            startInfo.ArgumentList.Add("--attachment-json");
            startInfo.ArgumentList.Add(attachmentPath);
            startInfo.ArgumentList.Add("--issued-at");
            startInfo.ArgumentList.Add("2026-12-09T15:00:00Z");

            using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start python3.");
            string stdout = await process.StandardOutput.ReadToEndAsync();
            string stderr = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            Assert.True(process.ExitCode == 0, $"mint failed: {stderr}".Trim());
            Assert.False(string.IsNullOrWhiteSpace(stdout));
            Assert.True(File.Exists(stdout.Trim()));

            accessor.HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim("tid", issuer.ToString("D")),
                        new Claim("oid", subject.ToString("D")),
                        new Claim("scp", "user_impersonation"),
                    ],
                    "fixture")),
            };

            const string section = SignedSystemicRemediationReviewedCaptureSource.Section;
            string scoped = $"{section}:Scopes:{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}";
            IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                [section + ":Enabled"] = "true",
                [section + ":SpoolRoot"] = spoolRoot,
                [scoped + ":Enabled"] = "true",
                [scoped + ":KeyId"] = "custodian-ci-key",
                [scoped + ":PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            }).Build();

            SignedSystemicRemediationReviewedCaptureSource source = new(configuration, accessor);
            SystemicRemediationReviewedCaptureAttachment? result =
                await source.TryReadForRunAsync(scope, runId, CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(expected.RecommendedOptionId, result!.RecommendedOptionId);
            Assert.Equal(expected.AttachmentDigestSha256, result.AttachmentDigestSha256);
        }
        finally
        {
            accessor.HttpContext = null;
            workspace.Delete(recursive: true);
        }
    }

    private static string ToPemPkcs8PrivateKey(ECDsa signer)
    {
        byte[] pkcs8 = signer.ExportPkcs8PrivateKey();
        string body = Convert.ToBase64String(pkcs8, Base64FormattingOptions.InsertLineBreaks);
        return $"-----BEGIN PRIVATE KEY-----\n{body}\n-----END PRIVATE KEY-----\n";
    }

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;

        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir, "ArchLucid.sln")))
            {
                return dir;
            }

            dir = Directory.GetParent(dir)?.FullName;
        }

        throw new InvalidOperationException("Repository root not found.");
    }
}