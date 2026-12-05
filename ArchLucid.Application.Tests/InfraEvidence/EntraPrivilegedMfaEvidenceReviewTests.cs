using ArchLucid.Application.InfraEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class EntraPrivilegedMfaEvidenceReviewTests
{
    private const string CompliantExport =
        """
        [
          {
            "state": "enabled",
            "conditions": { "roles": { "includeRoles": [ "62a94d76-088e-4428-bba9-7213eebf6501" ] } },
            "grantControls": {
              "authenticationStrength": {
                "allowedCombinations": [ "phishingResistant" ]
              }
            }
          }
        ]
        """;

    [Fact]
    public void Evaluate_returns_insufficient_when_entra_exports_are_missing()
    {
        Assert.Equal(
            EntraPrivilegedMfaEvidenceReview.Verdict.InsufficientEvidence,
            EntraPrivilegedMfaEvidenceReview.Evaluate(
                directoryRoleAssignmentsCollected: false,
                conditionalAccessPoliciesCollected: true,
                phishingResistantMfaRequiredForPrivilegedRoles: true));
    }

    [Fact]
    public void Parser_and_review_require_phishing_resistant_privileged_policy()
    {
        Assert.True(EntraConditionalAccessPrivilegedMfaParser.TryRequiresPhishingResistantMfaForPrivileged(
            CompliantExport, out bool required));
        Assert.True(required);
        Assert.Equal(
            EntraPrivilegedMfaEvidenceReview.Verdict.Compliant,
            EntraPrivilegedMfaEvidenceReview.Evaluate(true, true, required));
    }

    [Fact]
    public void Evaluate_marks_noncompliant_when_privileged_policy_lacks_phishing_resistant_grant()
    {
        const string weak =
            """
            [
              {
                "state": "enabled",
                "conditions": { "roles": { "includeRoles": [ "role-a" ] } },
                "grantControls": { "operator": "AND", "builtInControls": [ "mfa" ] }
              }
            ]
            """;
        Assert.True(EntraConditionalAccessPrivilegedMfaParser.TryRequiresPhishingResistantMfaForPrivileged(
            weak, out bool required));
        Assert.False(required);
        Assert.Equal(
            EntraPrivilegedMfaEvidenceReview.Verdict.NonCompliant,
            EntraPrivilegedMfaEvidenceReview.Evaluate(true, true, required));
    }
}