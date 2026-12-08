using ArchLucid.Integrations.AwsExtractor;

using FluentAssertions;

namespace ArchLucid.Application.Tests.AwsExtractor;

[Trait("Category", "Unit")]
public sealed class AwsIamRoleArnTests
{
    [Fact]
    public void TryGetAccountId_accepts_aws_us_gov_partition_role_arn()
    {
        const string roleArn = "arn:aws-us-gov:iam::123456789012:role/ReadOnly";

        bool parsed = AwsIamRoleArn.TryGetAccountId(roleArn, out string accountId);

        parsed.Should().BeTrue();
        accountId.Should().Be("123456789012");
    }

    [Fact]
    public void EnsureAccountMatches_accepts_aws_us_gov_partition_role_arn()
    {
        const string roleArn = "arn:aws-us-gov:iam::123456789012:role/ReadOnly";

        Action act = () => AwsIamRoleArn.EnsureAccountMatches("123456789012", roleArn);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAccountMatches_rejects_an_iam_policy_arn_as_a_role_arn()
    {
        const string policyArn = "arn:aws:iam::123456789012:policy/ReadOnly";

        Action act = () => AwsIamRoleArn.EnsureAccountMatches("123456789012", policyArn);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void TryGetAccountId_rejects_role_arn_whose_account_field_uses_fullwidth_digits()
    {
        const string roleArn = "arn:aws:iam::\uFF11\uFF12\uFF13\uFF14\uFF15\uFF16\uFF17\uFF18\uFF19\uFF10\uFF11\uFF12:role/ReadOnly";

        bool parsed = AwsIamRoleArn.TryGetAccountId(roleArn, out string accountId);

        parsed.Should().BeFalse();
        accountId.Should().BeEmpty();
    }

    [Fact]
    public void EnsureAccountMatches_rejects_role_arn_whose_account_field_uses_fullwidth_digits()
    {
        const string roleArn = "arn:aws:iam::\uFF11\uFF12\uFF13\uFF14\uFF15\uFF16\uFF17\uFF18\uFF19\uFF10\uFF11\uFF12:role/ReadOnly";

        Action act = () => AwsIamRoleArn.EnsureAccountMatches("123456789012", roleArn);

        act.Should().Throw<ArgumentException>();
    }
}
