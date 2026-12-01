using ArchLucid.Decisioning.Governance.PolicyPacks;
using ArchLucid.Persistence.Governance;

namespace ArchLucid.Persistence.Tests.Governance;
[Trait("Category", "Unit")]

public sealed class InMemoryPolicyPackVersionRepositoryTests
{
    [SkippableFact]
    public async Task Mutating_input_or_read_result_does_not_modify_storage()
    {
        InMemoryPolicyPackVersionRepository repository = new();
        PolicyPackVersion version = new()
        {
            PolicyPackId = Guid.NewGuid(),
            Version = "1.0.0",
            ContentJson = "{}",
        };

        await repository.CreateAsync(version, CancellationToken.None);
        version.ContentJson = "changed input";
        PolicyPackVersion? fetched = await repository.GetByPackAndVersionAsync(
            version.PolicyPackId, version.Version, CancellationToken.None);
        fetched!.ContentJson.Should().Be("{}");

        fetched.ContentJson = "changed result";
        PolicyPackVersion? reread = await repository.GetByPackAndVersionAsync(
            version.PolicyPackId, version.Version, CancellationToken.None);
        reread!.ContentJson.Should().Be("{}");
    }

    [SkippableFact]
    public async Task CreateAsync_null_throws()
    {
        InMemoryPolicyPackVersionRepository sut = new();

        Func<Task> act = async () => await sut.CreateAsync(null!, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [SkippableFact]
    public async Task GetByPackAndVersionAsync_finds_row_when_query_has_surrounding_whitespace()
    {
        InMemoryPolicyPackVersionRepository sut = new();
        Guid packId = Guid.NewGuid();

        await sut.UpsertPublishedVersionAsync(packId, "1.0.0", "{}", CancellationToken.None);

        PolicyPackVersion? found = await sut.GetByPackAndVersionAsync(packId, " 1.0.0 ", CancellationToken.None);

        found.Should().NotBeNull();
        found!.Version.Should().Be("1.0.0");
    }

    [SkippableFact]
    public async Task GetByPackAndVersionAsync_finds_row_with_version_casing_only_difference()
    {
        InMemoryPolicyPackVersionRepository sut = new();
        Guid packId = Guid.NewGuid();

        await sut.UpsertPublishedVersionAsync(packId, "v1.0.0", "{}", CancellationToken.None);

        PolicyPackVersion? found = await sut.GetByPackAndVersionAsync(packId, "V1.0.0", CancellationToken.None);

        found.Should().NotBeNull();
        found!.Version.Should().Be("v1.0.0");
        found.ContentJson.Should().Be("{}");
    }

    [SkippableFact]
    public async Task GetByPackAndVersionAsync_finds_row()
    {
        InMemoryPolicyPackVersionRepository sut = new();
        Guid packId = Guid.NewGuid();
        PolicyPackVersion v = new()
        {
            PolicyPackId = packId,
            Version = "1.0.0",
            ContentJson = "{}",
            IsPublished = false
        };

        await sut.CreateAsync(v, CancellationToken.None);

        PolicyPackVersion? found = await sut.GetByPackAndVersionAsync(packId, "1.0.0", CancellationToken.None);

        found.Should().NotBeNull();
        found.ContentJson.Should().Be("{}");
    }

    [SkippableFact]
    public async Task UpdateAsync_replaces_matching_id()
    {
        InMemoryPolicyPackVersionRepository sut = new();
        PolicyPackVersion v = new()
        {
            PolicyPackVersionId = Guid.NewGuid(),
            PolicyPackId = Guid.NewGuid(),
            Version = "1.0.0",
            ContentJson = "a",
            IsPublished = false
        };

        await sut.CreateAsync(v, CancellationToken.None);
        v.ContentJson = "b";
        await sut.UpdateAsync(v, CancellationToken.None);

        PolicyPackVersion? found =
            await sut.GetByPackAndVersionAsync(v.PolicyPackId, "1.0.0", CancellationToken.None);

        found!.ContentJson.Should().Be("b");
    }

    [SkippableFact]
    public async Task UpsertPublishedVersionAsync_insert_then_update_returns_previous_content()
    {
        InMemoryPolicyPackVersionRepository sut = new();
        Guid packId = Guid.NewGuid();

        (PolicyPackVersion first, string? prev1) =
            await sut.UpsertPublishedVersionAsync(packId, "1.0.0", "{}", CancellationToken.None);

        prev1.Should().BeNull();
        first.IsPublished.Should().BeTrue();

        (PolicyPackVersion second, string? prev2) =
            await sut.UpsertPublishedVersionAsync(packId, "1.0.0", "{\"x\":1}", CancellationToken.None);

        second.ContentJson.Should().Be("{\"x\":1}");
        prev2.Should().Be("{}");
    }

    [SkippableFact]
    public async Task UpsertPublishedVersionAsync_operator_retry_with_version_casing_only_updates_existing_row()
    {
        InMemoryPolicyPackVersionRepository sut = new();
        Guid packId = Guid.NewGuid();

        (PolicyPackVersion first, string? prev1) =
            await sut.UpsertPublishedVersionAsync(packId, "v1.0.0", "{}", CancellationToken.None);

        prev1.Should().BeNull();
        first.Version.Should().Be("v1.0.0");

        (PolicyPackVersion second, string? prev2) =
            await sut.UpsertPublishedVersionAsync(packId, "V1.0.0", "{}", CancellationToken.None);

        prev2.Should().Be("{}");
        second.PolicyPackVersionId.Should().Be(first.PolicyPackVersionId);
        second.Version.Should().Be("v1.0.0");

        IReadOnlyList<PolicyPackVersion> list = await sut.ListByPackAsync(packId, CancellationToken.None);
        list.Should().ContainSingle();
    }

    [Fact]
    public async Task ListByPackAsync_caps_metadata_history_but_keeps_older_version_body_readable()
    {
        var repository = new InMemoryPolicyPackVersionRepository();
        Guid packId = Guid.NewGuid();
        DateTime start = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
        CancellationToken ct = CancellationToken.None;
        for (int i = 0; i <= 200; i++)
        {
            await repository.CreateAsync(new PolicyPackVersion
            {
                PolicyPackId = packId,
                Version = $"1.0.{i}",
                ContentJson = "{}",
                CreatedUtc = start.AddSeconds(i),
            }, ct);
        }

        IReadOnlyList<PolicyPackVersion> history = await repository.ListByPackAsync(packId, ct);
        history.Should().HaveCount(200);
        history[0].Version.Should().Be("1.0.200");
        history[^1].Version.Should().Be("1.0.1");
        history.Should().OnlyContain(item => item.ContentJson == string.Empty);
        (await repository.GetByPackAndVersionAsync(packId, "1.0.0", ct))!.ContentJson.Should().Be("{}");
    }

    [Fact]
    public async Task ListByPackAsync_breaks_creation_time_ties_in_sql_id_order()
    {
        var repository = new InMemoryPolicyPackVersionRepository();
        Guid packId = Guid.NewGuid();
        DateTime timestamp = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
        Guid firstInserted = Guid.Parse("f0000000-0000-0000-0000-000000000001");
        Guid secondInserted = Guid.Parse("10000000-0000-0000-0000-000000000002");
        CancellationToken ct = CancellationToken.None;

        await repository.CreateAsync(new PolicyPackVersion
        {
            PolicyPackId = packId, PolicyPackVersionId = firstInserted, Version = "1.0.0", CreatedUtc = timestamp,
            ContentJson = "{}",
        }, ct);
        await repository.CreateAsync(new PolicyPackVersion
        {
            PolicyPackId = packId, PolicyPackVersionId = secondInserted, Version = "1.0.1", CreatedUtc = timestamp,
            ContentJson = "{}",
        }, ct);

        (await repository.ListByPackAsync(packId, ct)).Select(version => version.PolicyPackVersionId)
            .Should().Equal(secondInserted, firstInserted);
    }

    [SkippableFact]
    public async Task ListByPackAsync_orders_newest_first()
    {
        InMemoryPolicyPackVersionRepository sut = new();
        Guid packId = Guid.NewGuid();
        DateTime older = TimeProvider.System.UtcNowDateTime().AddHours(-2);
        DateTime newer = TimeProvider.System.UtcNowDateTime().AddHours(-1);

        await sut.CreateAsync(
            new PolicyPackVersion
            {
                PolicyPackId = packId,
                Version = "0.9.0",
                ContentJson = "{}",
                CreatedUtc = older,
                IsPublished = true
            },
            CancellationToken.None);

        await sut.CreateAsync(
            new PolicyPackVersion
            {
                PolicyPackId = packId,
                Version = "1.0.0",
                ContentJson = "{}",
                CreatedUtc = newer,
                IsPublished = true
            },
            CancellationToken.None);

        IReadOnlyList<PolicyPackVersion> list = await sut.ListByPackAsync(packId, CancellationToken.None);

        list[0].Version.Should().Be("1.0.0");
        list[1].Version.Should().Be("0.9.0");
        list.Should().OnlyContain(v => v.ContentJson == string.Empty);
    }

    [SkippableFact]
    public async Task ListByPackAsync_omits_content_json_while_get_returns_body()
    {
        InMemoryPolicyPackVersionRepository sut = new();
        Guid packId = Guid.NewGuid();
        const string body = """{"metadata":{"k":1}}""";

        await sut.CreateAsync(
            new PolicyPackVersion
            {
                PolicyPackId = packId,
                Version = "1.0.0",
                ContentJson = body,
                IsPublished = true,
            },
            CancellationToken.None);

        IReadOnlyList<PolicyPackVersion> list = await sut.ListByPackAsync(packId, CancellationToken.None);
        PolicyPackVersion? detail = await sut.GetByPackAndVersionAsync(packId, "1.0.0", CancellationToken.None);

        list.Should().ContainSingle();
        list[0].ContentJson.Should().BeEmpty();
        detail.Should().NotBeNull();
        detail!.ContentJson.Should().Be(body);
    }
    [SkippableFact]
    public async Task UpdateAsync_preserves_version_identity_and_creation_time()
    {
        InMemoryPolicyPackVersionRepository sut = new();
        Guid packId = Guid.NewGuid();
        DateTime createdUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        PolicyPackVersion stored = new()
        {
            PolicyPackId = packId,
            Version = "1.0.0",
            ContentJson = "{}",
            CreatedUtc = createdUtc,
        };
        await sut.CreateAsync(stored, CancellationToken.None);

        await sut.UpdateAsync(new PolicyPackVersion
        {
            PolicyPackVersionId = stored.PolicyPackVersionId,
            PolicyPackId = Guid.NewGuid(),
            Version = "2.0.0",
            ContentJson = "{\"updated\":true}",
            CreatedUtc = createdUtc.AddDays(1),
            IsPublished = true,
        }, CancellationToken.None);

        PolicyPackVersion? found = await sut.GetByPackAndVersionAsync(packId, "1.0.0", CancellationToken.None);
        found.Should().NotBeNull();
        found!.CreatedUtc.Should().Be(createdUtc);
        found.ContentJson.Should().Be("{\"updated\":true}");
        found.IsPublished.Should().BeTrue();
    }
}
