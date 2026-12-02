using ArchLucid.Persistence.Data.Infrastructure;

namespace ArchLucid.Persistence.Tests.Data.Infrastructure;

[Trait("Category", "Unit")]
public sealed class MigrationCatalogMutexScopeTests
{
    private const string SampleConnectionString =
        "Server=(localdb)\\mssqllocaldb;Database=ArchLucidMutexTest;Integrated Security=true;TrustServerCertificate=true;";

    [SkippableFact]
    public void Acquire_Throws_WhenConnectionStringNull()
    {
        Action act = () => MigrationCatalogMutexScope.Acquire(null!, TimeSpan.FromSeconds(1));

        act.Should().Throw<ArgumentNullException>().WithParameterName("connectionString");
    }

    [SkippableFact]
    public async Task Dispose_IsIdempotent_AndReleasesMutexForSameCatalog()
    {
        using (MigrationCatalogMutexScope first = MigrationCatalogMutexScope.Acquire(
                   SampleConnectionString, TimeSpan.FromMinutes(1)))
        {
            // The using statement calls Dispose a second time on the owning thread.
            first.Dispose();
        }

        // A mutex is recursive on its owning thread. Reacquiring on that thread
        // cannot prove release; use a dedicated different thread instead.
        await Task.Factory.StartNew(
            () =>
            {
                using MigrationCatalogMutexScope second = MigrationCatalogMutexScope.Acquire(
                    SampleConnectionString, TimeSpan.FromSeconds(5));
                second.Should().NotBeNull();
            },
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
    }

    [SkippableFact]
    public async Task Acquire_ReleasesAbandonedOwnershipBeforeReportingFailure()
    {
        string catalogKey = $"{SampleConnectionString}Application Name={Guid.NewGuid():N};";
        MigrationCatalogMutexScope? abandonedScope = null;
        Exception? ownerError = null;
        Thread owner = new(() =>
        {
            try
            {
                abandonedScope = MigrationCatalogMutexScope.Acquire(catalogKey, TimeSpan.FromSeconds(5));
            }
            catch (Exception exception)
            {
                ownerError = exception;
            }
        }) { IsBackground = true };
        owner.Start();
        Assert.True(owner.Join(TimeSpan.FromSeconds(6)));
        Assert.Null(ownerError);
        Assert.NotNull(abandonedScope);

        // Keep the initial handle open so the named mutex survives thread exit.
        using (abandonedScope)
        {
            Assert.Throws<AbandonedMutexException>(() =>
                MigrationCatalogMutexScope.Acquire(catalogKey, TimeSpan.FromSeconds(5)));

            // A different thread must acquire, since a thread can recursively acquire its own mutex.
            await Task.Factory.StartNew(
                () =>
                {
                    using MigrationCatalogMutexScope next =
                        MigrationCatalogMutexScope.Acquire(catalogKey, TimeSpan.FromSeconds(1));
                },
                CancellationToken.None,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }
    }

    [SkippableFact]
    public async Task Acquire_ThrowsTimeoutException_WhenSameCatalogAlreadyLocked()
    {
        using ManualResetEventSlim holderReady = new(false);
        using ManualResetEventSlim releaseHolder = new(false);
        Exception? backgroundError = null;

        Task holder = Task.Run(() =>
        {
            try
            {
                using (MigrationCatalogMutexScope.Acquire(SampleConnectionString, TimeSpan.FromMinutes(1)))
                {
                    holderReady.Set();
                    releaseHolder.Wait(TimeSpan.FromSeconds(30));
                }
            }
            catch (Exception ex)
            {
                backgroundError = ex;
            }
        });

        holderReady.Wait(TimeSpan.FromSeconds(10)).Should().BeTrue("background task should acquire mutex");
        backgroundError.Should().BeNull();

        try
        {
            Action act = () => MigrationCatalogMutexScope.Acquire(SampleConnectionString, TimeSpan.FromMilliseconds(200));

            act.Should().Throw<TimeoutException>()
                .WithMessage("*waiting for exclusive database migration lock*");
        }
        finally
        {
            releaseHolder.Set();
        }

        await holder;
        backgroundError.Should().BeNull();
    }
}
