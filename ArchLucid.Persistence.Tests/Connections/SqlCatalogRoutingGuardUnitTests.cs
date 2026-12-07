using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Connections;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SqlCatalogRoutingGuardUnitTests
{
    [Theory]
    [InlineData(
        "Server=localhost;Database=ArchLucidSystem;Encrypt=True",
        "Server=localhost;Database=ArchLucidSystem;Encrypt=True",
        true)]
    [InlineData(
        "Server=localhost;Database=ArchLucidTenantA;Encrypt=True",
        "Server=localhost;Database=ArchLucidSystem;Encrypt=True",
        false)]
    public void TargetsSameCatalog_compares_initial_catalog_case_insensitively(
        string leftConnectionString,
        string rightConnectionString,
        bool expected)
    {
        SqlCatalogRoutingGuard.TargetsSameCatalog(leftConnectionString, rightConnectionString)
            .Should()
            .Be(expected);
    }

    [Theory]
    [InlineData(null, "Server=localhost;Database=System;Encrypt=True")]
    [InlineData("Server=localhost;Database=Tenant;Encrypt=True", null)]
    [InlineData("   ", "Server=localhost;Database=System;Encrypt=True")]
    [InlineData("Server=localhost;Encrypt=True", "Server=localhost;Database=System;Encrypt=True")]
    public void TargetsSameCatalog_whitespace_null_or_missing_catalog_returns_false(
        string? leftConnectionString,
        string? rightConnectionString)
    {
        SqlCatalogRoutingGuard.TargetsSameCatalog(leftConnectionString!, rightConnectionString!)
            .Should()
            .BeFalse();
    }

    [Fact]
    public void TargetsSameCatalog_malformed_connection_string_returns_false()
    {
        SqlCatalogRoutingGuard.TargetsSameCatalog("not-a-connection-string", "also||broken")
            .Should()
            .BeFalse();
    }

    [Fact]
    public void RequireTenantProductCatalog_same_catalog_as_system_throws_control_plane_message()
    {
        const string shared =
            "Server=localhost;Database=ArchLucidSystem;Encrypt=True;TrustServerCertificate=True";

        Action act = () => SqlCatalogRoutingGuard.RequireTenantProductCatalog(shared, shared);

        act.Should().Throw<TenantIsolationException>()
            .WithMessage("*control-plane catalog*");
    }

    [Fact]
    public void RequireTenantProductCatalog_missing_initial_catalog_throws()
    {
        const string system =
            "Server=localhost;Database=ArchLucidSystem;Encrypt=True;TrustServerCertificate=True";
        const string tenantMissingCatalog =
            "Server=localhost;Encrypt=True;TrustServerCertificate=True";

        Action act = () => SqlCatalogRoutingGuard.RequireTenantProductCatalog(tenantMissingCatalog, system);

        act.Should().Throw<TenantIsolationException>()
            .WithMessage("*explicit product and control-plane catalogs*");
    }
}
