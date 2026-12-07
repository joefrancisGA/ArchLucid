using System.Text.Json;

using ArchLucid.Application.Scim;
using ArchLucid.Application.Scim.RoleMapping;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scim;
using ArchLucid.Core.Scim.Filtering;
using ArchLucid.Core.Scim.Models;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Scim;
using ArchLucid.Persistence.Tenancy;
using ArchLucid.Persistence.Transactions;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Scim;

[Trait("Suite", "Core")]
public sealed class ScimUsersServiceUnitTests
{
    [Fact]
    public void ScimUserResourceParser_trimmed_external_id_collides_with_existing_trimmed_value()
    {
        using JsonDocument doc = JsonDocument.Parse(
            """
            {
              "userName": "alice@example.com",
              "externalId": "  ext-1  "
            }
            """);

        (string _, string? _, bool _, string externalId) = ScimUserResourceParser.ParseUser(doc.RootElement);

        externalId.Should().Be("ext-1");
    }

    [Fact]
    public async Task CreateAsync_empty_user_object_throws_parse_exception()
    {
        Guid tenantId = Guid.NewGuid();
        ScimUserService sut = CreateService(new InMemoryScimUserRepository(), new InMemoryTenantRepository());

        using JsonDocument body = JsonDocument.Parse("{}");

        Func<Task> act = () => sut.CreateAsync(tenantId, body.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimUserResourceParseException>();
    }

    [Fact]
    public async Task CreateAsync_trimmed_external_id_conflicts_with_existing_user()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument body = JsonDocument.Parse(
            """
            {
              "userName": "bob@example.com",
              "externalId": "  ext-1  ",
              "active": true
            }
            """);

        Func<Task> act = () => sut.CreateAsync(tenantId, body.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimConflictException>();
    }

    [Fact]
    public async Task CreateAsync_duplicate_user_name_throws_conflict()
    {
        // RFC 7643 requires userName to be unique. A second live user with a different externalId
        // and only a case change still collides for Entra "userName eq" matching.
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        await tenants.InsertTenantAsync(
            tenantId,
            "SCIM UserName Tenant",
            $"slug-{tenantId:N}",
            TenantTier.Enterprise,
            null,
            TenantDataRegions.Default,
            CancellationToken.None,
            enterpriseScimSeatsLimit: 10);
        ScimUserService sut = CreateService(users, tenants);

        using JsonDocument first = JsonDocument.Parse(
            """
            {
              "userName": "alice@example.com",
              "externalId": "ext-1",
              "active": true
            }
            """);

        await sut.CreateAsync(tenantId, first.RootElement, CancellationToken.None);

        using JsonDocument second = JsonDocument.Parse(
            """
            {
              "userName": "ALICE@example.com",
              "externalId": "ext-2",
              "active": true
            }
            """);

        Func<Task> act = () => sut.CreateAsync(tenantId, second.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimConflictException>();
    }

    [Fact]
    public async Task ReplaceAsync_duplicate_external_id_throws_conflict()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord first = await users.InsertAsync(
            tenantId,
            "ext-a",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        ScimUserRecord second = await users.InsertAsync(
            tenantId,
            "ext-b",
            "bob@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument body = JsonDocument.Parse(
            """
            {
              "userName": "bob@example.com",
              "externalId": "ext-a",
              "active": true
            }
            """);

        Func<Task> act = () => sut.ReplaceAsync(tenantId, second.Id, body.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimConflictException>();
        first.ExternalId.Should().Be("ext-a");
    }

    [Fact]
    public async Task CreateAsync_releases_reserved_seat_when_insert_fails()
    {
        Guid tenantId = Guid.NewGuid();
        Mock<IScimUserRepository> users = new();
        Mock<ITenantRepository> tenants = new();

        users
            .Setup(r => r.GetByExternalIdAsync(tenantId, "alice@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScimUserRecord?)null);

        tenants
            .Setup(t => t.TryIncrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        tenants
            .Setup(t => t.DecrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        users
            .Setup(r => r.InsertAsync(
                tenantId,
                "alice@example.com",
                "alice@example.com",
                null,
                true,
                null,
                ScimResolvedRoleOrigin.Unknown,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("simulated insert failure"));

        ScimUserService sut = CreateService(users, tenants);

        using JsonDocument body = JsonDocument.Parse(
            """
            {
              "userName": "alice@example.com",
              "active": true
            }
            """);

        Func<Task> act = () => sut.CreateAsync(tenantId, body.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();

        tenants.Verify(
            t => t.DecrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ReplaceAsync_compensates_seat_when_persistence_fails_after_activation()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        Mock<ITenantRepository> tenants = new();
        ScimUserRecord existing = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            false,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        tenants
            .Setup(t => t.TryIncrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        tenants
            .Setup(t => t.DecrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IScimUserRepository> usersMock = new();
        usersMock
            .Setup(r => r.GetByIdAsync(tenantId, existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        usersMock
            .Setup(r => r.GetByExternalIdAsync(tenantId, "ext-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        usersMock
            .Setup(r => r.ListGroupKeysForUserAsync(tenantId, existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(string DisplayName, string ExternalId)>());

        usersMock
            .Setup(r => r.ReplaceAsync(
                tenantId,
                existing.Id,
                "ext-1",
                "alice@example.com",
                null,
                true,
                null,
                ScimResolvedRoleOrigin.Unknown,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("simulated replace failure"));

        ScimUserService sut = CreateService(usersMock, tenants);

        using JsonDocument body = JsonDocument.Parse(
            """
            {
              "userName": "alice@example.com",
              "externalId": "ext-1",
              "active": true
            }
            """);

        Func<Task> act = () => sut.ReplaceAsync(tenantId, existing.Id, body.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();

        tenants.Verify(
            t => t.DecrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task PatchAsync_does_not_compensate_seat_when_audit_log_fails_after_successful_patch()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        Mock<ITenantRepository> tenants = new();
        ScimUserRecord existing = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            false,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        tenants
            .Setup(t => t.TryIncrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Mock<IAuditService> audit = new();
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("simulated audit failure"));

        ScimUserService sut = CreateService(users, tenants.Object, audit.Object);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "active", "value": true }]
            }
            """);

        Func<Task> act = () => sut.PatchAsync(tenantId, existing.Id, patch.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();

        (await users.GetByIdAsync(tenantId, existing.Id, CancellationToken.None))!.Active.Should().BeTrue();
        tenants.Verify(
            t => t.DecrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ReplaceAsync_does_not_compensate_seat_when_audit_log_fails_after_successful_replace()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        Mock<ITenantRepository> tenants = new();
        ScimUserRecord existing = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            false,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        tenants
            .Setup(t => t.TryIncrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Mock<IAuditService> audit = new();
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("simulated audit failure"));

        ScimUserService sut = CreateService(users, tenants.Object, audit.Object);

        using JsonDocument body = JsonDocument.Parse(
            """
            {
              "userName": "alice@example.com",
              "externalId": "ext-1",
              "active": true
            }
            """);

        Func<Task> act = () => sut.ReplaceAsync(tenantId, existing.Id, body.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();

        (await users.GetByIdAsync(tenantId, existing.Id, CancellationToken.None))!.Active.Should().BeTrue();
        tenants.Verify(
            t => t.DecrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeactivateAsync_restores_seat_when_persistence_fails()
    {
        Guid tenantId = Guid.NewGuid();
        ScimUserRecord existing = new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ExternalId = "ext-1",
            UserName = "alice@example.com",
            Active = true,
            ResolvedRoleOrigin = ScimResolvedRoleOrigin.Unknown,
        };

        Mock<IScimUserRepository> users = new();
        users
            .Setup(r => r.GetByIdAsync(tenantId, existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        users
            .Setup(r => r.DeactivateAsync(tenantId, existing.Id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("simulated deactivate failure"));

        Mock<ITenantRepository> tenants = new();
        tenants
            .Setup(t => t.DecrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        tenants
            .Setup(t => t.TryIncrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        ScimUserService sut = CreateService(users, tenants);

        Func<Task> act = () => sut.DeactivateAsync(tenantId, existing.Id, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();

        tenants.Verify(
            t => t.DecrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()),
            Times.Once);

        tenants.Verify(
            t => t.TryIncrementEnterpriseScimSeatAsync(tenantId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task PatchAsync_directory_removed_user_rejects_active_true_patch()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        await sut.DeactivateAsync(tenantId, created.Id, CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [
                { "op": "replace", "path": "active", "value": true }
              ]
            }
            """);

        Func<Task> act = () => sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimNotFoundException>(
            "directory-removed rows must not reactivate via PATCH; POST reprovision only");
    }

    [Fact]
    public async Task ListAsync_whitespace_only_filter_returns_unfiltered_page()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        await users.InsertAsync(
            tenantId,
            "ext-a",
            "a@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        (IReadOnlyList<ScimUserRecord> items, int total) =
            await sut.ListAsync(tenantId, "   ", 1, 100, CancellationToken.None);

        total.Should().Be(1);
        items.Should().ContainSingle(static u => u.UserName == "a@example.com");
    }

    [Fact]
    public async Task ListAsync_null_filter_matches_empty_string_filter_totals()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        await users.InsertAsync(
            tenantId,
            "ext-a",
            "a@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        (IReadOnlyList<ScimUserRecord> omitted, int totalOmitted) =
            await sut.ListAsync(tenantId, null, 1, 100, CancellationToken.None);
        (IReadOnlyList<ScimUserRecord> empty, int totalEmpty) =
            await sut.ListAsync(tenantId, string.Empty, 1, 100, CancellationToken.None);

        totalOmitted.Should().Be(1);
        totalEmpty.Should().Be(totalOmitted);
        empty.Select(static u => u.Id).Should().BeEquivalentTo(omitted.Select(static u => u.Id));
    }

    [Fact]
    public async Task DeactivateAsync_when_user_already_inactive_does_not_decrement_seat_again()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        await tenants.InsertTenantAsync(
            tenantId,
            "SCIM DELETE Inactive Tenant",
            $"slug-{tenantId:N}",
            TenantTier.Enterprise,
            null,
            TenantDataRegions.Default,
            CancellationToken.None,
            enterpriseScimSeatsLimit: 10);
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "active", "value": false }]
            }
            """);

        await sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        TenantRecord? afterPatch = await tenants.GetByIdAsync(tenantId, CancellationToken.None);
        afterPatch!.EnterpriseSeatsUsed.Should().Be(0);

        await sut.DeactivateAsync(tenantId, created.Id, CancellationToken.None);

        TenantRecord? afterDelete = await tenants.GetByIdAsync(tenantId, CancellationToken.None);
        afterDelete!.EnterpriseSeatsUsed.Should().Be(0);
    }

    [Fact]
    public async Task DeactivateAsync_throws_not_found_when_user_already_directory_removed()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        await sut.DeactivateAsync(tenantId, created.Id, CancellationToken.None);

        Func<Task> secondDelete = () => sut.DeactivateAsync(tenantId, created.Id, CancellationToken.None);

        await secondDelete.Should().ThrowAsync<ScimNotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_after_directory_remove_reactivates_same_external_id()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        await tenants.InsertTenantAsync(
            tenantId,
            "SCIM Reactivation Tenant",
            $"slug-{tenantId:N}",
            TenantTier.Enterprise,
            null,
            TenantDataRegions.Default,
            CancellationToken.None,
            enterpriseScimSeatsLimit: 10);
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        await sut.DeactivateAsync(tenantId, created.Id, CancellationToken.None);

        using JsonDocument body = JsonDocument.Parse(
            """
            {
              "userName": "alice@example.com",
              "externalId": "ext-1",
              "active": true
            }
            """);

        ScimUserRecord reactivated = await sut.CreateAsync(tenantId, body.RootElement, CancellationToken.None);

        reactivated.Id.Should().Be(created.Id);
        reactivated.ExternalId.Should().Be("ext-1");
        reactivated.Active.Should().BeTrue();
        reactivated.DirectoryRemovedUtc.Should().BeNull();
    }

    [Fact]
    public async Task ReplaceAsync_tombstoned_external_id_throws_conflict()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord removed = await users.InsertAsync(
            tenantId,
            "ext-removed",
            "removed@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        await sut.DeactivateAsync(tenantId, removed.Id, CancellationToken.None);

        ScimUserRecord active = await users.InsertAsync(
            tenantId,
            "ext-active",
            "active@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument body = JsonDocument.Parse(
            """
            {
              "userName": "active@example.com",
              "externalId": "ext-removed",
              "active": true
            }
            """);

        Func<Task> act = () => sut.ReplaceAsync(tenantId, active.Id, body.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimConflictException>();
    }

    [Fact]
    public async Task PatchAsync_tombstoned_external_id_throws_conflict()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord removed = await users.InsertAsync(
            tenantId,
            "ext-removed",
            "removed@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        await sut.DeactivateAsync(tenantId, removed.Id, CancellationToken.None);

        ScimUserRecord active = await users.InsertAsync(
            tenantId,
            "ext-active",
            "active@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [
                { "op": "replace", "path": "externalId", "value": "ext-removed" }
              ]
            }
            """);

        Func<Task> act = () => sut.PatchAsync(tenantId, active.Id, patch.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimConflictException>();
    }

    [Fact]
    public async Task PatchAsync_active_false_on_already_inactive_user_does_not_decrement_seats_again()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        await tenants.InsertTenantAsync(
            tenantId,
            "SCIM Seat Guard Tenant",
            $"slug-{tenantId:N}",
            TenantTier.Enterprise,
            null,
            TenantDataRegions.Default,
            CancellationToken.None,
            enterpriseScimSeatsLimit: 10);
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument firstPatch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "active", "value": false }]
            }
            """);

        await sut.PatchAsync(tenantId, created.Id, firstPatch.RootElement, CancellationToken.None);

        TenantRecord? afterFirstPatch = await tenants.GetByIdAsync(tenantId, CancellationToken.None);
        afterFirstPatch!.EnterpriseSeatsUsed.Should().Be(0);

        using JsonDocument secondPatch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "active", "value": false }]
            }
            """);

        await sut.PatchAsync(tenantId, created.Id, secondPatch.RootElement, CancellationToken.None);

        TenantRecord? afterSecondPatch = await tenants.GetByIdAsync(tenantId, CancellationToken.None);
        afterSecondPatch!.EnterpriseSeatsUsed.Should().Be(0);
    }

    [Fact]
    public async Task ListAsync_external_id_filter_excludes_directory_removed_users()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-removed",
            "removed@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        await sut.DeactivateAsync(tenantId, created.Id, CancellationToken.None);

        ScimFilterNode filter = new ScimComparisonNode("externalId", "eq", "ext-removed");
        (IReadOnlyList<ScimUserRecord> items, int total) =
            await sut.ListAsync(tenantId, @"externalId eq ""ext-removed""", 1, 100, CancellationToken.None);

        total.Should().Be(0);
        items.Should().BeEmpty();

        ScimUserRecord? tombstoned = await users.GetByExternalIdAsync(tenantId, "ext-removed", CancellationToken.None);
        tombstoned.Should().NotBeNull();
        tombstoned!.DirectoryRemovedUtc.Should().NotBeNull();
        ScimFilterInMemoryEvaluator.Matches(tombstoned, filter).Should().BeTrue(
            "filter predicate matches the tombstoned row; ListAsync must exclude directory-removed rows first");
    }

    [Fact]
    public async Task ListAsync_external_id_filter_matches_case_exact_per_rfc7643()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        ScimUserService sut = CreateService(users, new InMemoryTenantRepository());

        await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        (IReadOnlyList<ScimUserRecord> items, int total) =
            await sut.ListAsync(tenantId, @"externalId eq ""EXT-1""", 1, 100, CancellationToken.None);

        total.Should().Be(0);
        items.Should().BeEmpty();

        (items, total) = await sut.ListAsync(tenantId, @"externalId eq ""ext-1""", 1, 100, CancellationToken.None);
        total.Should().Be(1);
        items.Should().ContainSingle(u => u.ExternalId == "ext-1");
    }

    [Fact]
    public async Task ListAsync_userName_filter_matches_case_insensitive()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        ScimUserService sut = CreateService(users, new InMemoryTenantRepository());

        await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        (IReadOnlyList<ScimUserRecord> items, int total) =
            await sut.ListAsync(tenantId, @"userName eq ""ALICE@example.com""", 1, 100, CancellationToken.None);

        total.Should().Be(1);
        items.Should().ContainSingle(u => u.UserName == "alice@example.com");
    }

    [Fact]
    public async Task CreateAsync_external_id_case_variant_does_not_conflict_with_existing_user()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        await tenants.InsertTenantAsync(
            tenantId,
            "SCIM externalId Tenant",
            $"slug-{tenantId:N}",
            TenantTier.Enterprise,
            null,
            TenantDataRegions.Default,
            CancellationToken.None,
            enterpriseScimSeatsLimit: 10);
        ScimUserService sut = CreateService(users, tenants);

        await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument body = JsonDocument.Parse(
            """
            {
              "userName": "bob@example.com",
              "externalId": "EXT-1",
              "active": true
            }
            """);

        ScimUserRecord created = await sut.CreateAsync(tenantId, body.RootElement, CancellationToken.None);

        created.ExternalId.Should().Be("EXT-1");
        created.UserName.Should().Be("bob@example.com");
    }

    [Fact]
    public async Task ListAsync_filter_gives_and_precedence_over_or()
    {
        // RFC 7644 §3.4.2.2: not binds tighter than and, and and binds tighter than or.
        // Left-associative and/or drops the active user on the left of or when the right clause requires active eq false.
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        await users.InsertAsync(
            tenantId,
            "ext-keep",
            "keep-inactive@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        await users.InsertAsync(
            tenantId,
            "ext-drop",
            "drop-active@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        string filter = """userName eq "keep-inactive@example.com" or userName eq "drop-active@example.com" and active eq "false" """;
        (IReadOnlyList<ScimUserRecord> items, int total) =
            await sut.ListAsync(tenantId, filter, 1, 100, CancellationToken.None);

        total.Should().Be(1);
        items.Should().ContainSingle(u => u.UserName == "keep-inactive@example.com");
    }

    [Fact]
    public async Task ListAsync_active_eq_numeric_one_returns_only_active_users()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        await users.InsertAsync(
            tenantId,
            "ext-active",
            "active@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        await users.InsertAsync(
            tenantId,
            "ext-inactive",
            "inactive@example.com",
            null,
            false,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        (IReadOnlyList<ScimUserRecord> items, int total) =
            await sut.ListAsync(tenantId, @"active eq ""1""", 1, 100, CancellationToken.None);

        total.Should().Be(1);
        items.Should().ContainSingle(u => u.UserName == "active@example.com");
    }

    [Fact]
    public async Task PatchAsync_replace_active_numeric_zero_deactivates_user()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        await tenants.InsertTenantAsync(
            tenantId,
            "SCIM Numeric Active Tenant",
            $"slug-{tenantId:N}",
            TenantTier.Enterprise,
            null,
            TenantDataRegions.Default,
            CancellationToken.None,
            enterpriseScimSeatsLimit: 10);
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "active", "value": 0 }]
            }
            """);

        await sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        ScimUserRecord? updated = await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None);
        updated!.Active.Should().BeFalse();
    }

    [Fact]
    public async Task ReplaceAsync_numeric_zero_active_deactivates_user()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        await tenants.InsertTenantAsync(
            tenantId,
            "SCIM PUT Numeric Active Tenant",
            $"slug-{tenantId:N}",
            TenantTier.Enterprise,
            null,
            TenantDataRegions.Default,
            CancellationToken.None,
            enterpriseScimSeatsLimit: 10);
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument body = JsonDocument.Parse(
            """
            {
              "userName": "alice@example.com",
              "externalId": "ext-1",
              "active": 0
            }
            """);

        await sut.ReplaceAsync(tenantId, created.Id, body.RootElement, CancellationToken.None);

        ScimUserRecord? updated = await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None);
        updated!.Active.Should().BeFalse();
    }

    [Fact]
    public async Task ListAsync_start_index_above_total_returns_empty_page()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        (IReadOnlyList<ScimUserRecord> items, int total) =
            await sut.ListAsync(tenantId, null, 99, 10, CancellationToken.None);

        total.Should().Be(1);
        items.Should().BeEmpty();
    }

    [Fact]
    public void ScimUserResourceParser_preserves_outer_whitespace_on_optional_displayName()
    {
        using JsonDocument doc = JsonDocument.Parse(
            """
            {
              "userName": "alice@example.com",
              "externalId": "ext-1",
              "displayName": "  Alice  "
            }
            """);

        (_, string? displayName, _, _) = ScimUserResourceParser.ParseUser(doc.RootElement);

        displayName.Should().Be("  Alice  ");
    }

    [Fact]
    public async Task ListAsync_negative_count_clamped_to_empty_page()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        (IReadOnlyList<ScimUserRecord> items, int total) =
            await sut.ListAsync(tenantId, null, 1, -5, CancellationToken.None);

        total.Should().Be(1);
        items.Should().BeEmpty();
    }

    [Fact]
    public async Task ListAsync_count_zero_returns_empty_page_with_total_results()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        (IReadOnlyList<ScimUserRecord> items, int total) =
            await sut.ListAsync(tenantId, null, 1, 0, CancellationToken.None);

        total.Should().Be(1);
        items.Should().BeEmpty();
    }

    [Fact]
    public async Task ListAsync_count_above_max_clamped_to_200_items()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        for (int i = 0; i < 205; i++)
        {
            await users.InsertAsync(
                tenantId,
                $"ext-{i}",
                $"user{i}@example.com",
                null,
                true,
                null,
                ScimResolvedRoleOrigin.Unknown,
                CancellationToken.None);
        }

        (IReadOnlyList<ScimUserRecord> items, int total) =
            await sut.ListAsync(tenantId, null, 1, 10_000, CancellationToken.None);

        total.Should().Be(205);
        items.Should().HaveCount(200);
    }

    [Fact]
    public async Task GetAsync_returns_inactive_user_after_patch_deactivates_without_directory_remove()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        await tenants.InsertTenantAsync(
            tenantId,
            "SCIM Inactive GET Tenant",
            $"slug-{tenantId:N}",
            TenantTier.Enterprise,
            null,
            TenantDataRegions.Default,
            CancellationToken.None,
            enterpriseScimSeatsLimit: 10);
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "active", "value": false }]
            }
            """);

        await sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        ScimUserRecord? loaded = await sut.GetAsync(tenantId, created.Id, CancellationToken.None);

        loaded.Should().NotBeNull();
        loaded!.Active.Should().BeFalse();
        loaded.DirectoryRemovedUtc.Should().BeNull();
    }

    [Fact]
    public async Task PatchAsync_replace_active_invalid_string_throws()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "active", "value": "not-a-bool" }]
            }
            """);

        Func<Task> act = () => sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimUserResourceParseException>();
        (await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None))!.Active.Should().BeTrue();
    }

    [Fact]
    public async Task ReplaceAsync_invalid_string_active_throws()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument body = JsonDocument.Parse(
            """
            {
              "userName": "alice@example.com",
              "externalId": "ext-1",
              "active": "not-a-bool"
            }
            """);

        Func<Task> act = () => sut.ReplaceAsync(tenantId, created.Id, body.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimUserResourceParseException>();
        (await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None))!.Active.Should().BeTrue();
    }

    [Fact]
    public async Task PatchAsync_replace_userName_whitespace_only_throws()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "userName", "value": "   " }]
            }
            """);

        Func<Task> act = () => sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimUserResourceParseException>();
        (await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None))!.UserName.Should().Be("alice@example.com");
    }

    [Fact]
    public async Task PatchAsync_replace_userName_to_another_users_name_throws_conflict()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        ScimUserRecord second = await users.InsertAsync(
            tenantId,
            "ext-2",
            "bob@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "userName", "value": "Alice@example.com" }]
            }
            """);

        Func<Task> act = () => sut.PatchAsync(tenantId, second.Id, patch.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimConflictException>();
        (await users.GetByIdAsync(tenantId, second.Id, CancellationToken.None))!.UserName.Should().Be("bob@example.com");
    }

    [Fact]
    public async Task PatchAsync_replace_externalId_whitespace_only_throws()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "externalId", "value": "   " }]
            }
            """);

        Func<Task> act = () => sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimUserResourceParseException>();
        (await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None))!.ExternalId.Should().Be("ext-1");
    }

    [Fact]
    public async Task PatchAsync_remove_displayName_clears_display_name()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            "Alice Example",
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "remove", "path": "displayName" }]
            }
            """);

        await sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        (await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None))!.DisplayName.Should().BeNull();
    }

    [Fact]
    public async Task PatchAsync_remove_userName_rejects_required_attribute()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            "Alice Example",
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "remove", "path": "userName" }]
            }
            """);

        Func<Task> act = () => sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        ScimUserResourceParseException ex = (await act.Should().ThrowAsync<ScimUserResourceParseException>()).Which;
        ex.ScimType.Should().Be("mutability");
        (await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None))!.UserName.Should().Be("alice@example.com");
    }

    [Fact]
    public async Task PatchAsync_remove_externalId_rejects_required_attribute()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            "Alice Example",
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "remove", "path": "externalId" }]
            }
            """);

        Func<Task> act = () => sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        ScimUserResourceParseException ex = (await act.Should().ThrowAsync<ScimUserResourceParseException>()).Which;
        ex.ScimType.Should().Be("mutability");
        (await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None))!.ExternalId.Should().Be("ext-1");
    }

    [Fact]
    public async Task PatchAsync_remove_active_rejects_required_attribute()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            "Alice Example",
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "remove", "path": "active" }]
            }
            """);

        Func<Task> act = () => sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        ScimUserResourceParseException ex = (await act.Should().ThrowAsync<ScimUserResourceParseException>()).Which;
        ex.ScimType.Should().Be("mutability");
        (await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None))!.Active.Should().BeTrue();
    }

    [Fact]
    public async Task PatchAsync_replace_displayName_whitespace_only_clears_display_name()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            "Alice Example",
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "displayName", "value": "   " }]
            }
            """);

        await sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        (await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None))!.DisplayName.Should().BeNull();
    }

    [Fact]
    public async Task PatchAsync_replace_displayName_non_string_throws()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            "Alice Example",
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "displayName", "value": 1 }]
            }
            """);

        Func<Task> act = () => sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimUserResourceParseException>();
        (await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None))!.DisplayName.Should().Be("Alice Example");
    }

    [Fact]
    public async Task PatchAsync_replace_userName_non_string_throws()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        ScimUserRecord created = await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        using JsonDocument patch = JsonDocument.Parse(
            """
            {
              "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
              "Operations": [{ "op": "replace", "path": "userName", "value": 1 }]
            }
            """);

        Func<Task> act = () => sut.PatchAsync(tenantId, created.Id, patch.RootElement, CancellationToken.None);

        await act.Should().ThrowAsync<ScimUserResourceParseException>();
        (await users.GetByIdAsync(tenantId, created.Id, CancellationToken.None))!.UserName.Should().Be("alice@example.com");
    }

    [Fact]
    public async Task ListAsync_normalizes_start_index_below_one()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryScimUserRepository users = new();
        InMemoryTenantRepository tenants = new();
        ScimUserService sut = CreateService(users, tenants);

        await users.InsertAsync(
            tenantId,
            "ext-1",
            "alice@example.com",
            null,
            true,
            null,
            ScimResolvedRoleOrigin.Unknown,
            CancellationToken.None);

        (IReadOnlyList<ScimUserRecord> items, int total) =
            await sut.ListAsync(tenantId, null, 0, 100, CancellationToken.None);

        total.Should().Be(1);
        items.Should().ContainSingle();
    }

    private static ScimUserService CreateService(IScimUserRepository users, ITenantRepository tenants)
    {
        return CreateService(users, tenants, Mock.Of<IAuditService>());
    }

    private static ScimUserService CreateService(IScimUserRepository users, ITenantRepository tenants, IAuditService audit)
    {
        return new ScimUserService(
            users,
            tenants,
            new GroupToRoleMapper(Options.Create(new ScimOptions())),
            audit,
            NullLogger<ScimUserService>.Instance,
            new InMemoryArchLucidUnitOfWorkFactory());
    }

    private static ScimUserService CreateService(Mock<IScimUserRepository> users, Mock<ITenantRepository> tenants)
    {
        return CreateService(users.Object, tenants.Object, Mock.Of<IAuditService>());
    }
}
