using ArchLucid.Contracts.User;

using FluentAssertions;

using Xunit;

namespace ArchLucid.Contracts.Tests;

[Trait("Category", "Unit")]
public sealed class CloudPlatformScopeValuesTests
{
    [Fact]
    public void Serialize_uses_evidence_only_key()
    {
        string json = CloudPlatformScopeValues.Serialize(
            new CloudPlatformScopeDto
            {
                EvidenceOnly = true,
                Azure = false,
                Aws = true,
                Gcp = false,
            });

        json.Should().Be("""{"evidence-only":true,"azure":false,"aws":true,"gcp":false}""");
    }

    [Fact]
    public void TryParse_returns_null_for_invalid_json()
    {
        CloudPlatformScopeValues.TryParse("{not-json").Should().BeNull();
    }

    [Fact]
    public void Default_scope_is_not_shared_across_requests_responses_or_fallbacks()
    {
        SetCloudPlatformScopeRequest request = new();
        bool originalAzure = request.Scope.Azure;
        try
        {
            request.Scope.Azure = false;

            CloudPlatformScopeValues.Default.Azure.Should().BeTrue();
            new SetCloudPlatformScopeRequest().Scope.Azure.Should().BeTrue();
            new UserPreferencesResponse().CloudPlatformScope.Azure.Should().BeTrue();
            CloudPlatformScopeValues.NormalizeOrDefault(null).Azure.Should().BeTrue();
            CloudPlatformScopeValues.NormalizeOrDefault("{invalid").Azure.Should().BeTrue();
        }
        finally
        {
            request.Scope.Azure = originalAzure;
        }
    }

    [Fact]
    public void NormalizeOrDefault_falls_back_when_unset()
    {
        CloudPlatformScopeDto scope = CloudPlatformScopeValues.NormalizeOrDefault(null);

        scope.EvidenceOnly.Should().BeTrue();
        scope.Azure.Should().BeTrue();
        scope.Aws.Should().BeTrue();
        scope.Gcp.Should().BeTrue();
    }
}
