using System.Data;

using ArchLucid.Persistence.Transactions;

using FluentAssertions;

using Moq;

namespace ArchLucid.Persistence.Tests.Transactions;

[Trait("Category", "Unit")]
public sealed class EnlistedConnectionTransactionPairTests
{
    [Fact]
    public void RequireBothOrNeither_allows_both_null()
    {
        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(null, null);

        act.Should().NotThrow();
    }

    [Fact]
    public void RequireBothOrNeither_allows_matching_pair()
    {
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(connection.Object);

        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(connection.Object, transaction.Object);

        act.Should().NotThrow();
    }

    [Fact]
    public void RequireBothOrNeither_rejects_connection_without_transaction()
    {
        Mock<IDbConnection> connection = new();

        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(connection.Object, null);

        act.Should().Throw<ArgumentException>().WithParameterName("transaction");
    }

    [Fact]
    public void RequireBothOrNeither_rejects_transaction_without_connection()
    {
        Mock<IDbTransaction> transaction = new();

        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(null, transaction.Object);

        act.Should().Throw<ArgumentException>().WithParameterName("connection");
    }

    [Fact]
    public void RequireBothOrNeither_rejects_mismatched_connection()
    {
        Mock<IDbConnection> connection = new();
        Mock<IDbConnection> otherConnection = new();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(otherConnection.Object);

        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(connection.Object, transaction.Object);

        act.Should().Throw<ArgumentException>().WithParameterName("transaction");
    }
}
