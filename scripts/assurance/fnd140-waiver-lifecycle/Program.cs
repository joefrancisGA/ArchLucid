using System.Text.Json;

using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

const string LegacyApproval = """
    {
      "RiskExceptionId": "11111111-0000-0000-0000-000000000000",
      "TenantId": "aaaaaaaa-0000-0000-0000-000000000000",
      "WorkspaceId": "bbbbbbbb-0000-0000-0000-000000000000",
      "ProjectId": "cccccccc-0000-0000-0000-000000000000",
      "FindingId": "finding-legacy",
      "RunId": "22222222-0000-0000-0000-000000000000",
      "ManifestId": "33333333-0000-0000-0000-000000000000",
      "OwnerUserId": "owner-legacy",
      "Rationale": "original approval rationale",
      "ExpiresAtUtc": "2026-01-07T12:00:00Z",
      "CreatedAtUtc": "2026-01-01T12:00:00Z",
      "CreatedByUserId": "approver-legacy",
      "Status": 0
    }
    """;

var approval = JsonSerializer.Deserialize<RiskExceptionRecord>(LegacyApproval)
    ?? throw new InvalidOperationException("Legacy approval did not deserialize.");
byte[] original = JsonSerializer.SerializeToUtf8Bytes(approval);
var tenant = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000000");
var workspace = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000000");
var project = Guid.Parse("cccccccc-0000-0000-0000-000000000000");
var expiry = new DateTimeOffset(2026, 1, 7, 12, 0, 0, TimeSpan.Zero);
int passed = 0;

Check(approval is { FindingId: "finding-legacy", OwnerUserId: "owner-legacy", CreatedByUserId: "approver-legacy",
    Rationale: "original approval rationale", EvidenceRef: null, Status: RiskExceptionStatus.Active }
    && approval.RiskExceptionId == Guid.Parse("11111111-0000-0000-0000-000000000000")
    && approval.RunId == Guid.Parse("22222222-0000-0000-0000-000000000000")
    && approval.ManifestId == Guid.Parse("33333333-0000-0000-0000-000000000000")
    && approval.ExpiresAtUtc == expiry
    && approval.CreatedAtUtc == new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero),
    "Legacy reader preserves the original decision, authority, timestamps and absence of evidence.");
Check(RiskExceptionScope.IsVisibleInScope(approval, Scope(tenant, workspace, project)),
    "The original exact scope remains visible.");
Guid foreign = Guid.Parse("dddddddd-0000-0000-0000-000000000000");
Check(!RiskExceptionScope.IsVisibleInScope(approval, Scope(foreign, workspace, project)), "Foreign tenant is excluded.");
Check(!RiskExceptionScope.IsVisibleInScope(approval, Scope(tenant, foreign, project)), "Foreign workspace is excluded.");
Check(!RiskExceptionScope.IsVisibleInScope(approval, Scope(tenant, workspace, foreign)), "Foreign project is excluded.");

Check(GovernanceWaiverExpiryWindow.CountExpiringWithinDays([approval], expiry, days: 0) == 1,
    "The existing reminder window includes the exact boundary.");
Check(GovernanceWaiverExpiryWindow.CountExpiringWithinDays([approval], expiry.AddTicks(1), days: 0) == 0,
    "The existing reminder window stops counting a past deadline even without an inventory event.");

string key = WaiverExpiryReminderIdempotency.BuildKey(approval.RiskExceptionId, expiry, 0);
Check(key == WaiverExpiryReminderIdempotency.BuildKey(approval.RiskExceptionId, expiry.ToOffset(TimeSpan.FromHours(4)), 0),
    "Replaying the same reminder deadline reuses the same key across time-zone offsets.");
Check(key != WaiverExpiryReminderIdempotency.BuildKey(approval.RiskExceptionId, expiry.AddTicks(1), 0),
    "A different deadline has a distinct reminder key.");
Check(key != WaiverExpiryReminderIdempotency.BuildKey(approval.RiskExceptionId, expiry, 7),
    "A different reminder boundary has a distinct key.");
Check(original.SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(approval)),
    "Scope, reminder and key evaluation leave the stored original approval bytes unchanged.");

Console.WriteLine($"Passed {passed} legacy waiver primitive checks. No database or notification transport was used.");

static ScopeContext Scope(Guid tenant, Guid workspace, Guid project) =>
    new() { TenantId = tenant, WorkspaceId = workspace, ProjectId = project };

void Check(bool condition, string assertion)
{
    if (!condition)
        throw new InvalidOperationException(assertion);
    passed++;
}
