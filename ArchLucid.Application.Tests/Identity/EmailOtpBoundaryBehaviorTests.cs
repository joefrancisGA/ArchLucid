using ArchLucid.Application.Identity;

namespace ArchLucid.Application.Tests.Identity;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class EmailOtpBoundaryBehaviorTests
{
    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(9)]
    [InlineData(10)]
    public void Numeric_codes_cover_the_supported_lengths(int length)
    {
        string code = EmailOtpCodeGenerator.GenerateNumericCode(length);

        Assert.Equal(length, code.Length);
        Assert.All(code, digit => Assert.InRange(digit, '0', '9'));
    }

    [Fact]
    public void Ten_digit_codes_use_the_full_first_digit_range()
    {
        string[] codes = Enumerable.Range(0, 64)
            .Select(_ => EmailOtpCodeGenerator.GenerateNumericCode(10))
            .ToArray();

        Assert.Contains(codes, code => code[0] >= '3');
    }

    [Fact]
    public void Generic_verification_denial_has_a_neutral_message()
    {
        EmailOtpVerifyResult result = AuthValidationResultMapper.ToEmailOtpVerifyFailure();

        Assert.False(result.Succeeded);
        Assert.Equal("Invalid or expired sign-in code.", result.FailureMessage);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_verification_denial_message_uses_the_configured_fallback(string message)
    {
        EmailOtpVerifyResult result = AuthValidationResultMapper.ToEmailOtpVerifyFailure(
            AuthValidationResult.Invalid(message), "Try again.");

        Assert.Equal("Try again.", result.FailureMessage);
    }

    [Fact]
    public void Explicit_verification_denial_message_is_preserved()
    {
        EmailOtpVerifyResult result = AuthValidationResultMapper.ToEmailOtpVerifyFailure(
            AuthValidationResult.Invalid("Try your organization sign-in."));

        Assert.Equal("Try your organization sign-in.", result.FailureMessage);
    }
}
