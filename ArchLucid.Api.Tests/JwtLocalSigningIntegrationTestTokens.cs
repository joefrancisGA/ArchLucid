using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;

using ArchLucid.Core.Scoping;

using Microsoft.IdentityModel.Tokens;

namespace ArchLucid.Api.Tests;

/// <summary>
///     JWTs for <see cref="JwtLocalSigningWebAppFactory" /> — PEM-signed access tokens with scope claims; matches
///     <see cref="ArchLucid.Api.Auth.Services.LocalTrialJwtIssuer" /> <c>notBefore</c> skew so CI/TestServer clock drift
///     cannot fail JwtBearer authentication (401) before controllers run.
/// </summary>
internal static class JwtLocalSigningIntegrationTestTokens
{
    internal static string MintBearerJwt(
        string privatePkcs8Pem,
        string issuer,
        string audience,
        string name,
        IReadOnlyList<string> roles) =>
        MintBearerJwt(
            privatePkcs8Pem,
            issuer,
            audience,
            name,
            roles,
            ScopeIds.DefaultTenant,
            ScopeIds.DefaultWorkspace,
            ScopeIds.DefaultProject);

    internal static string MintBearerJwt(
        string privatePkcs8Pem,
        string issuer,
        string audience,
        string name,
        IReadOnlyList<string> roles,
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid? objectId = null,
        bool delegated = false)
    {
        using RSA rsa = RSA.Create();
        rsa.ImportFromPem(privatePkcs8Pem);
        RSAParameters keyMaterial = rsa.ExportParameters(true);
        RsaSecurityKey signingKey = new(keyMaterial);
        SigningCredentials creds = new(signingKey, SecurityAlgorithms.RsaSha256);

        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, "test-sub"),
            new("name", name),
            new("tenant_id", tenantId.ToString("D")),
            new("workspace_id", workspaceId.ToString("D")),
            new("project_id", projectId.ToString("D"))
        ];

        if (objectId is { } oid)
            claims.Add(new Claim("oid", oid.ToString("D")));

        if (delegated)
        {
            claims.Add(new Claim("tid", tenantId.ToString("D")));
            claims.Add(new Claim("scp", "user_impersonation"));
        }

        claims.AddRange(roles.Select(r => new Claim("roles", r)));

        // Start validity well in the past so GitHub-hosted runners / TestServer VMs with multi-minute UTC skew cannot
        // reject the token at JwtBearer authentication (401 before controllers). Pair with PostConfigure ClockSkew on
        // JwtLocalSigningWebAppFactory (30 min) — wider than production PEM defaults (5 min).
        DateTime utcNow = TimeProvider.System.GetUtcNow().UtcDateTime;
        DateTime notBefore = utcNow.AddMinutes(-30);
        DateTime expires = utcNow.AddHours(1);

        JwtSecurityTokenHandler handler = new();
        JwtSecurityToken token = new(
            issuer,
            audience,
            claims,
            notBefore,
            expires,
            creds);

        return handler.WriteToken(token);
    }
}
