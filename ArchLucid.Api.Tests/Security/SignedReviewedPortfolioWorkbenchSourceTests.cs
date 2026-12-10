using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.Scoping;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

using Xunit;

namespace ArchLucid.Api.Tests.Security;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SignedReviewedPortfolioWorkbenchSourceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("exact", true)]
    [InlineData("bad-signature", false)]
    [InlineData("wrong-project", false)]
    [InlineData("wrong-purpose", false)]
    [InlineData("no-actor-grant", false)]
    [InlineData("expired", false)]
    [InlineData("withdrawn", false)]
    public async Task Workbench_source_accepts_only_current_signed_evidence_for_the_exact_delegated_actor_and_project(
        string scenario, bool available)
    {
        var directory = Directory.CreateTempSubdirectory("fnd121-reviewed-portfolio-");
        using ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        HttpContextAccessor accessor = new();
        try
        {
            var scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            Guid issuer = Guid.NewGuid(), subject = Guid.NewGuid();
            string actor = $"jwt:{issuer:D}:{subject:D}";
            accessor.HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new("tid", issuer.ToString("D")), new("oid", subject.ToString("D")), new("scp", "user_impersonation")], "fixture")),
            };
            const string section = SignedReviewedPortfolioWorkbenchSource.Section;
            string scoped = $"{section}:Scopes:{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}";
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                [section + ":Enabled"] = "true",
                [section + ":SpoolRoot"] = directory.FullName,
                [scoped + ":Enabled"] = "true",
                [scoped + ":KeyId"] = "fixture-key",
                [scoped + ":PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            }).Build();
            var pinnedScope = scenario == "wrong-project"
                ? ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid()) : scope;
            var binding = new PortfolioBinding(ProjectSnapshotScopeKey.Create(pinnedScope, Guid.NewGuid()),
                new string('A', 64), "policy", "engine", "risk");
            var graph = new PortfolioOptimizationPin(binding, new string('B', 64));
            var planning = new PortfolioOptimizationRequest(graph, "objective", "constraint",
                new("USD", 1, [], 1), [], [], [], new(graph, "ranking", [], 1), new(100, 10, TimeSpan.FromSeconds(1)));
            var input = new ReviewedPortfolioWorkbenchInput(scenario == "expired" ? Now : Now.AddMinutes(5),
                new string('C', 64), new(binding, true, [], [], [], [], []), new(graph, new string('D', 64)),
                new(planning, new([], []), 1));
            var proof = new SignedReviewedPortfolioWorkbenchSource.Attestation(
                scenario == "wrong-purpose" ? SignedReviewedOperationalPlanSource.Purpose : SignedReviewedPortfolioWorkbenchSource.Purpose,
                1, Now.AddMinutes(-1), scenario == "no-actor-grant" ? [$"jwt:{issuer:D}:{Guid.NewGuid():D}"] : [actor], input);
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(proof, SignedReviewedOperationalPlanSource.Wire);
            byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

            if (scenario == "bad-signature") signature[0] ^= 1;
            string project = Path.Combine(directory.FullName, scope.TenantId.ToString("N"), scope.WorkspaceId.ToString("N"),
                scope.ProjectId.ToString("N"));
            Directory.CreateDirectory(project);

            if (scenario != "withdrawn")
                File.WriteAllBytes(Path.Combine(project, scope.ProjectId.ToString("N") + SignedReviewedPortfolioWorkbenchSource.Suffix),
                    JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope("fixture-key", payload, signature)));

            var source = new SignedReviewedPortfolioWorkbenchSource(configuration, accessor, new Clock());
            var result = await source.ReadAsync(scope, CancellationToken.None);

            if (available)
                Assert.Equal(input.Pin, Assert.IsType<ReviewedPortfolioWorkbenchInput>(result).Pin);
            else
                Assert.Null(result);
        }
        finally
        {
            accessor.HttpContext = null;
            directory.Delete(recursive: true);
        }
    }

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
