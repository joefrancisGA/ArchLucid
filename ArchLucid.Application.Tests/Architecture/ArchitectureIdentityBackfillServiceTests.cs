using System.Data.SqlTypes;

using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Drafts;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Repositories;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class ArchitectureIdentityBackfillServiceTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
    };

    private static readonly ScopeContext OtherTenantScope = new()
    {
        TenantId = Guid.Parse("99999999-9999-9999-9999-999999999999"),
        WorkspaceId = Scope.WorkspaceId,
        ProjectId = Scope.ProjectId,
    };

    [Fact]
    public async Task BackfillScopeAsync_two_same_named_drafts_create_two_distinct_identities()
    {
        (ArchitectureIdentityBackfillService sut, InMemoryDraftRequestRepository draftRepository, InMemoryArchitectureIdentityRepository identityRepository, _, _) = CreateSut();

        DraftRequestResponse firstDraft = await CreateDraftAsync(
            draftRepository,
            "Platform",
            "First platform draft with enough characters.");
        DraftRequestResponse secondDraft = await CreateDraftAsync(
            draftRepository,
            "Platform",
            "Second platform draft with enough characters.");

        ArchitectureIdentityBackfillReport report = await sut.BackfillScopeAsync(Scope, CancellationToken.None);

        report.OrphanDraftsLinked.Should().Be(2);
        report.TotalMutations.Should().Be(2);

        DraftRequestResponse? reloadedFirst = await draftRepository.GetAsync(
            Scope.TenantId,
            Scope.WorkspaceId,
            Scope.ProjectId,
            firstDraft.DraftId,
            CancellationToken.None);
        DraftRequestResponse? reloadedSecond = await draftRepository.GetAsync(
            Scope.TenantId,
            Scope.WorkspaceId,
            Scope.ProjectId,
            secondDraft.DraftId,
            CancellationToken.None);

        reloadedFirst!.ArchitectureId.Should().NotBeNull();
        reloadedSecond!.ArchitectureId.Should().NotBeNull();
        reloadedFirst.ArchitectureId!.Value.Should().NotBe(reloadedSecond.ArchitectureId!.Value);

        var page = await identityRepository.ListAsync(Scope, 1, 50, includeArchived: true, actorOidForShareFilter: null, CancellationToken.None);
        page.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task BackfillScopeAsync_links_spawned_draft_to_existing_run_architecture()
    {
        (ArchitectureIdentityBackfillService sut, InMemoryDraftRequestRepository draftRepository, InMemoryArchitectureIdentityRepository identityRepository, InMemoryRunRepository runRepository, _) = CreateSut();

        Guid runId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        ArchitectureIdentityRecord identity = await identityRepository.CreateAsync(Scope, "Payments API", null);

        await runRepository.SaveAsync(
            new RunRecord
            {
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ScopeProjectId = Scope.ProjectId,
                RunId = runId,
                ProjectId = "payments-api",
                PackageOrigin = ArchitecturePackageOrigin.Created,
                ArchitectureId = identity.ArchitectureId,
                CreatedUtc = DateTime.UtcNow,
            },
            CancellationToken.None);

        DraftRequestResponse draft = await draftRepository.CreateAsync(
            Scope.TenantId,
            Scope.WorkspaceId,
            Scope.ProjectId,
            "operator-1",
            new DraftRequestDocument
            {
                SystemName = "Payments API",
                FreeTextIntent = "Spawned draft with enough characters for validation.",
            },
            CancellationToken.None);

        await draftRepository.UpdateAsync(
            Scope.TenantId,
            Scope.WorkspaceId,
            Scope.ProjectId,
            draft.DraftId,
            DraftRequestStatus.RunSpawned,
            draft.Document,
            redirectReason: null,
            spawnedRunId: runId.ToString("N"),
            CancellationToken.None);

        ArchitectureIdentityBackfillReport report = await sut.BackfillScopeAsync(Scope, CancellationToken.None);

        report.SpawnedDraftsLinked.Should().Be(1);
        report.OrphanDraftsLinked.Should().Be(0);

        DraftRequestResponse? reloaded = await draftRepository.GetAsync(
            Scope.TenantId,
            Scope.WorkspaceId,
            Scope.ProjectId,
            draft.DraftId,
            CancellationToken.None);

        reloaded!.ArchitectureId.Should().Be(identity.ArchitectureId);
    }

    [Fact]
    public async Task BackfillScopeAsync_second_run_is_idempotent()
    {
        (ArchitectureIdentityBackfillService sut, InMemoryDraftRequestRepository draftRepository, _, _, _) = CreateSut();

        await CreateDraftAsync(draftRepository, "Platform", "Draft with enough characters for validation.");

        ArchitectureIdentityBackfillReport first = await sut.BackfillScopeAsync(Scope, CancellationToken.None);
        ArchitectureIdentityBackfillReport second = await sut.BackfillScopeAsync(Scope, CancellationToken.None);

        first.OrphanDraftsLinked.Should().Be(1);
        second.TotalMutations.Should().Be(0);
    }

    [Fact]
    public async Task BackfillScopeAsync_does_not_attach_cross_tenant_spawned_run()
    {
        (ArchitectureIdentityBackfillService sut, InMemoryDraftRequestRepository draftRepository, InMemoryArchitectureIdentityRepository identityRepository, InMemoryRunRepository runRepository, _) = CreateSut();

        ArchitectureIdentityRecord otherTenantIdentity =
            await identityRepository.CreateAsync(OtherTenantScope, "Foreign platform", null);
        Guid foreignRunId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

        await runRepository.SaveAsync(
            new RunRecord
            {
                TenantId = OtherTenantScope.TenantId,
                WorkspaceId = OtherTenantScope.WorkspaceId,
                ScopeProjectId = OtherTenantScope.ProjectId,
                RunId = foreignRunId,
                ProjectId = "foreign",
                PackageOrigin = ArchitecturePackageOrigin.Created,
                ArchitectureId = otherTenantIdentity.ArchitectureId,
                CreatedUtc = DateTime.UtcNow,
            },
            CancellationToken.None);

        DraftRequestResponse draft = await draftRepository.CreateAsync(
            Scope.TenantId,
            Scope.WorkspaceId,
            Scope.ProjectId,
            "operator-1",
            new DraftRequestDocument
            {
                SystemName = "Platform",
                FreeTextIntent = "Local draft with enough characters for validation.",
            },
            CancellationToken.None);

        await draftRepository.UpdateAsync(
            Scope.TenantId,
            Scope.WorkspaceId,
            Scope.ProjectId,
            draft.DraftId,
            DraftRequestStatus.RunSpawned,
            draft.Document,
            redirectReason: null,
            spawnedRunId: foreignRunId.ToString("N"),
            CancellationToken.None);

        ArchitectureIdentityBackfillReport report = await sut.BackfillScopeAsync(Scope, CancellationToken.None);

        report.SpawnedDraftsLinked.Should().Be(0);
        report.OrphanDraftsLinked.Should().Be(1);

        DraftRequestResponse? reloaded = await draftRepository.GetAsync(
            Scope.TenantId,
            Scope.WorkspaceId,
            Scope.ProjectId,
            draft.DraftId,
            CancellationToken.None);

        reloaded!.ArchitectureId.Should().NotBe(otherTenantIdentity.ArchitectureId);
    }

    [Fact]
    public async Task BackfillScopeAsync_pre_canceled_leaves_the_draft_unmodified()
    {
        (ArchitectureIdentityBackfillService sut, InMemoryDraftRequestRepository drafts, _, _, _) = CreateSut();
        DraftRequestResponse draft = await CreateDraftAsync(drafts, "Platform", "Draft needs an architecture identity.");

        CancellationToken canceled = new(true);
        Func<Task> backfill = () => sut.BackfillScopeAsync(Scope, canceled);
        var failure = await backfill.Should().ThrowAsync<OperationCanceledException>();
        failure.Which.CancellationToken.Should().Be(canceled);

        DraftRequestResponse? unchanged = await drafts.GetAsync(
            Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId, draft.DraftId, CancellationToken.None);
        unchanged!.ArchitectureId.Should().BeNull();
    }

    [Fact]
    public async Task BackfillScopeAsync_reaches_eligible_rows_after_a_full_ineligible_page_and_reruns_cleanly()
    {
        (ArchitectureIdentityBackfillService sut, InMemoryDraftRequestRepository drafts,
            InMemoryArchitectureIdentityRepository identities, InMemoryRunRepository runs,
            InMemoryArchitectureRequestRepository requests) = CreateSut();

        const int batchSize = 500;
        DateTime createdUtc = new(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < batchSize; i++)
            await SaveRunAsync(Guid.NewGuid(), ArchitecturePackageOrigin.Reviewed, createdUtc);

        Guid alreadyLinkedRunId = Guid.NewGuid();
        ArchitectureIdentityRecord existing = await identities.CreateAsync(Scope, "Existing platform", null);
        await SaveRunAsync(alreadyLinkedRunId, ArchitecturePackageOrigin.Created, createdUtc,
            architectureId: existing.ArchitectureId);

        Guid createdRunId = Guid.NewGuid();
        await requests.CreateAsync(new ArchitectureRequest
        {
            RequestId = "created-request",
            SystemName = "Recovered platform name",
        });
        await SaveRunAsync(createdRunId, ArchitecturePackageOrigin.Created, createdUtc.AddTicks(1), "created-request");

        Guid reviewRunId = Guid.NewGuid();
        await requests.CreateAsync(new ArchitectureRequest
        {
            RequestId = "review-request",
            WorkflowIntent = ArchitectureWorkflowIntent.StartReview,
            PriorRunId = createdRunId.ToString("D"),
        });
        await SaveRunAsync(reviewRunId, ArchitecturePackageOrigin.Reviewed, createdUtc.AddTicks(2), "review-request");

        List<DraftRequestResponse> seededDrafts = [];
        for (int i = 0; i <= batchSize; i++)
            seededDrafts.Add(await CreateDraftAsync(drafts, "Platform", "Draft needs an architecture identity."));

        DraftRequestResponse spawned = seededDrafts
            .OrderBy(draft => draft.CreatedUtc)
            .ThenBy(draft => new SqlGuid(draft.DraftId))
            .Last();
        await drafts.UpdateAsync(Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId, spawned.DraftId,
            DraftRequestStatus.RunSpawned, spawned.Document, redirectReason: null,
            spawnedRunId: alreadyLinkedRunId.ToString("D"), CancellationToken.None);

        // Bound the original infinite loop so this regression also fails cleanly on unpatched master.
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(5));
        ArchitectureIdentityBackfillReport report = await sut.BackfillScopeAsync(Scope, timeout.Token);

        report.SpawnedDraftsLinked.Should().Be(1);
        report.CreatedRunsLinked.Should().Be(1);
        report.ReviewRunsLinked.Should().Be(1);
        report.OrphanDraftsLinked.Should().Be(batchSize);
        report.DisplayNamesRefreshed.Should().Be(1);
        report.TotalMutations.Should().Be(batchSize + 4);

        DraftRequestResponse? linkedDraft = await drafts.GetAsync(
            Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId, spawned.DraftId, CancellationToken.None);
        linkedDraft!.ArchitectureId.Should().Be(existing.ArchitectureId);
        RunRecord? linkedCreated = await runs.GetByIdAsync(Scope, createdRunId, CancellationToken.None);
        RunRecord? linkedReview = await runs.GetByIdAsync(Scope, reviewRunId, CancellationToken.None);
        linkedCreated!.ArchitectureId.Should().NotBeNull();
        linkedReview!.ArchitectureId.Should().Be(linkedCreated.ArchitectureId);

        (await sut.BackfillScopeAsync(Scope, timeout.Token)).TotalMutations.Should().Be(0);

        Task SaveRunAsync(Guid id, string origin, DateTime created, string? requestId = null, Guid? architectureId = null) =>
            runs.SaveAsync(new RunRecord
            {
                RunId = id,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ScopeProjectId = Scope.ProjectId,
                ProjectId = "platform",
                PackageOrigin = origin,
                ArchitectureId = architectureId,
                ArchitectureRequestId = requestId,
                CreatedUtc = created,
            }, CancellationToken.None);
    }

    private static async Task<DraftRequestResponse> CreateDraftAsync(
        InMemoryDraftRequestRepository draftRepository,
        string systemName,
        string freeTextIntent)
    {
        return await draftRepository.CreateAsync(
            Scope.TenantId,
            Scope.WorkspaceId,
            Scope.ProjectId,
            "operator-1",
            new DraftRequestDocument
            {
                SystemName = systemName,
                FreeTextIntent = freeTextIntent,
            },
            CancellationToken.None);
    }

    private static (
        ArchitectureIdentityBackfillService Sut,
        InMemoryDraftRequestRepository DraftRepository,
        InMemoryArchitectureIdentityRepository IdentityRepository,
        InMemoryRunRepository RunRepository,
        InMemoryArchitectureRequestRepository RequestRepository) CreateSut()
    {
        InMemoryDraftRequestRepository draftRepository = new();
        InMemoryRunRepository runRepository = new();
        InMemoryArchitectureIdentityRepository identityRepository = new(draftRepository, runRepository);
        InMemoryArchitectureRequestRepository requestRepository = new();
        ArchitectureIdentityService identityService = ArchitectureIdentityServiceTestSupport.Create(
            identityRepository,
            runRepository,
            draftRepository);
        ArchitectureIdentityBackfillService sut = new(
            identityService,
            identityRepository,
            runRepository,
            draftRepository,
            requestRepository);

        return (sut, draftRepository, identityRepository, runRepository, requestRepository);
    }
}
