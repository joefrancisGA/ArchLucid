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
    public void RequireBothOrNeither_allows_both_provided_when_transaction_belongs_to_connection()
    {
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(connection.Object);

        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(connection.Object, transaction.Object);
        act.Should().NotThrow();
    }

    [Fact]
    public void RequireBothOrNeither_rejects_mismatched_pair()
    {
        Action missingTx = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(Mock.Of<IDbConnection>(), null);
        Action missingConn = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(null, Mock.Of<IDbTransaction>());
        missingTx.Should().Throw<ArgumentException>();
        missingConn.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void RequireBothOrNeither_rejects_transaction_from_other_connection()
    {
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(Mock.Of<IDbConnection>());

        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(connection.Object, transaction.Object);
        act.Should().Throw<ArgumentException>();
    }
}