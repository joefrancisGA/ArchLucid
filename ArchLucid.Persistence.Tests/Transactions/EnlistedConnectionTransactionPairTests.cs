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
    public void RequireBothOrNeither_allows_paired_connection_and_transaction()
    {
        IDbConnection connection = Mock.Of<IDbConnection>();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(connection);

        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction.Object);

        act.Should().NotThrow();
    }

    [Fact]
    public void RequireBothOrNeither_rejects_mismatched_nullability_with_param_name()
    {
        Action missingTx = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(Mock.Of<IDbConnection>(), null);
        Action missingConn = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(null, Mock.Of<IDbTransaction>());

        missingTx.Should().Throw<ArgumentException>()
            .Where(ex => ex.ParamName == "transaction");
        missingConn.Should().Throw<ArgumentException>()
            .Where(ex => ex.ParamName == "connection");
    }

    [Fact]
    public void RequireBothOrNeither_rejects_transaction_from_different_connection()
    {
        IDbConnection connection = Mock.Of<IDbConnection>();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(Mock.Of<IDbConnection>());

        Action act = () => EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction.Object);

        act.Should().Throw<ArgumentException>()
            .Where(ex => ex.ParamName == "transaction");
    }
}
