using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Tenancy;

using Moq;

namespace ArchLucid.Persistence.Tests.Tenancy;
[Trait("Category", "Unit")]

public sealed class SqlTenantHardPurgeServiceTests
{
    [Fact]
    public void Ctor_throws_when_connection_factory_null()
    {
        Action act = () => _ = new SqlTenantHardPurgeService(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("connectionFactory");
    }

    [Fact]
    public async Task PurgeTenantAsync_throws_ArgumentNullException_when_options_null()
    {
        SqlTenantHardPurgeService sut = new(Mock.Of<ITenantSqlConnectionFactory>());

        Func<Task> act = async () =>
            await sut.PurgeTenantAsync(Guid.NewGuid(), null!, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("options");
    }

    [Fact]
    public async Task Empty_tenant_is_rejected_before_open()
    {
        var factory = new Mock<ITenantSqlConnectionFactory>(MockBehavior.Strict);
        SqlTenantHardPurgeService sut = new(factory.Object);
        Func<Task> act = () => sut.PurgeTenantAsync(Guid.Empty, new TenantHardPurgeOptions(), CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>().WithParameterName("tenantId");
        factory.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Hard_purge_uses_the_explicit_tenant_and_restores_the_caller_scope()
    {
        Guid selectedTenant = Guid.NewGuid();
        var caller = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid() };
        using IDisposable boundary = AmbientScopeContext.Push(caller);
        var factory = new Mock<ITenantSqlConnectionFactory>(MockBehavior.Strict);
        factory.Setup(f => f.CreateOpenConnectionAsync(CancellationToken.None))
            .Callback(() => AmbientScopeContext.CurrentOverride!.TenantId.Should().Be(selectedTenant))
            .ThrowsAsync(new InvalidOperationException("Stop after recording the selected tenant."));
        SqlTenantHardPurgeService sut = new(factory.Object);
        Func<Task> act = () => sut.PurgeTenantAsync(selectedTenant, new TenantHardPurgeOptions(), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Stop after recording the selected tenant.");
        factory.Verify(f => f.CreateOpenConnectionAsync(CancellationToken.None), Times.Once);
        AmbientScopeContext.CurrentOverride.Should().BeSameAs(caller);
    }

    [Fact]
    public void BuildPurgeSql_Returns_parameterized_delete_for_allowlisted_table()
    {
        string sql = SqlTenantHardPurgeService.BuildPurgeSql("dbo.UsageEvents");

        sql.Should()
            .Be("DELETE TOP (@Cap) FROM dbo.UsageEvents WHERE TenantId = @TenantId");
    }

    [Fact]
    public void BuildPurgeSql_Throws_InvalidOperationException_when_table_not_allowlisted()
    {
        Action act = () => SqlTenantHardPurgeService.BuildPurgeSql("dbo.Injected; DROP TABLE dbo.Tenants;--");

        act.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("*not in the approved tenant-scoped purge list*");
    }

    [Fact]
    public void BuildPurgeSql_Throws_ArgumentNullException_when_table_null()
    {
        Action act = () => SqlTenantHardPurgeService.BuildPurgeSql(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("table");
    }
}
