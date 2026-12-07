using System.Data;

using ArchLucid.Persistence.Transactions;

using FluentAssertions;

using Moq;

namespace ArchLucid.Persistence.Tests.Transactions;

public sealed class EnlistedConnectionTransactionPairTests
{
    [Fact]
    public void RequireBothOrNeither_allows_both_null()
    {
        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(null, null);

        act.Should().NotThrow();
    }

    [Fact]
    public void RequireBothOrNeither_allows_both_non_null()
    {
        IDbConnection connection = Mock.Of<IDbConnection>();
        IDbTransaction transaction = Mock.Of<IDbTransaction>();

        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);

        act.Should().NotThrow();
    }

    [Fact]
    public void RequireBothOrNeither_rejects_connection_without_transaction()
    {
        IDbConnection connection = Mock.Of<IDbConnection>();

        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, null);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*both be provided*");
    }

    [Fact]
    public void RequireBothOrNeither_rejects_transaction_without_connection()
    {
        IDbTransaction transaction = Mock.Of<IDbTransaction>();

        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(null, transaction);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*both be provided*");
    }
}
