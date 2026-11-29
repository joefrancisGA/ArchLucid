import type { ProductLineAssignment } from "@/lib/product-line/product-line-assignment";

/**
 * Canonical product-line assignments for operator nav hrefs.
 *
 * ## How assignments resolve
 *
 * 1. **Exact href** in this map or {@link PRODUCT_LINE_EXTRA_ASSIGNMENTS} wins.
 * 2. Else longest {@link PRODUCT_LINE_NESTED_PREFIXES} match inherits the parent assignment.
 * 3. Else **architecture** ({@link DEFAULT_PRODUCT_LINE_ASSIGNMENT}).
 *
 * Use `both` for Infrastructure + shared Administration/Internal. Use explicit `architecture` when a
 * path must stay off Security even under a shared prefix (recycle bin under workspace-settings).
 *
 * ## Shuffle workflow
 *
 * Edit this file for committed defaults, or `/internal/product-line` for a browser-only overlay
 * (localStorage). Dual local start: Architecture :3000 + Security :3001 via `start-local-api-and-ui.ps1`.
 *
 * Security product spine: the `operate-infrastructure` group (`/governance/infrastructure/*`),
 * ARC-AMPE compliance posture under `operate-policy` and related Approval rows, inventory intake
 * (cloud connections / extract-upload), and OpSec factory pages that already sit under Approval nav.
 */
export const PRODUCT_LINE_NAV_ASSIGNMENTS: Readonly<
  Record<string, ProductLineAssignment>
> = {
  "/": "both",

  // Compliance posture — ARC-AMPE pack assignment, effective rules, and cloud-evidence findings.
  "/governance/policy-packs": "both",
  "/governance/standards-and-rules": "both",
  "/governance/findings": "both",

  // Infrastructure evidence workbenches (operate-infrastructure).
  "/governance/infrastructure": "both",
  "/governance/infrastructure/drift": "both",
  "/governance/infrastructure/terraform": "both",
  "/governance/infrastructure/diagrams": "both",
  "/governance/infrastructure/diagram-reconcile": "both",
  "/governance/infrastructure/resources": "both",
  "/governance/infrastructure/declared-connections": "both",
  "/governance/infrastructure/ask": "both",
  "/governance/infrastructure/remediation": "both",
  "/governance/infrastructure/extract-upload": "security",

  // Operational-security factory (still parked under Approval nav today).
  "/governance/remediation-factory": "both",
  "/governance/remediation-patterns": "both",
  "/governance/audit-evidence": "both",

  // SecureNow Security shell — personal assigned-to-me queue (canonical URL; nav reshapes from governance href).

  // Inventory collection and outbound remediation bridges.
  "/integrations/cloud-connections": "both",
  "/integrations/jira": "both",
  "/integrations/azure-boards": "architecture",
  "/integrations/servicenow": "both",
  "/integrations/teams": "both",
  "/integrations/slack": "architecture",
  "/integrations/webhooks": "architecture",

  // Shared tenant administration.
  "/administration": "both",
  "/administration/notifications": "both",
  "/administration/workspace-settings": "both",
  // White-label branding is an Architecture tenant-admin surface — SecureNow uses fixed consumer chrome (SN).
  "/administration/branding": "architecture",
  "/administration/users": "both",
  "/administration/identity-providers": "both",
  // SCIM directory provisioning is an Architecture tenant-admin surface — not in SecureNow nav (SN).
  "/administration/scim-provisioning": "architecture",
  "/administration/billing": "architecture",
  "/administration/security-trust": "both",
  "/administration/connection-status": "both",
  "/administration/model-governance": "both",
  "/administration/extract-upload": "architecture",
  "/administration/system-health": "both",
  // Support workspace is an Architecture tenant-admin surface — not in SecureNow nav (SN).
  "/administration/support": "architecture",

  // Recycle bin restores architecture projects — keep it off the Security shell even though
  // `/administration/workspace-settings` itself is shared (exact match beats the nested prefix).
  "/administration/workspace-settings/recycle-bin": "architecture",

  // Shared operator diagnostics (Internal). Architecture-only GTM rows stay unlisted.
  "/internal/health": "both",
  "/internal/deployment-status": "architecture",
  "/internal/configuration": "both",
  "/internal/failed-integration-messages": "both",
  "/internal/operational-errors": "both",
  "/internal/tenants": "both",
  "/internal/tenant-health": "both",
  "/internal/product-line": "architecture",
};

/**
 * Destinations that are not sidebar rows but must remain reachable in the Security shell
 * (settings hub leaves, OAuth returns).
 */
export const PRODUCT_LINE_EXTRA_ASSIGNMENTS: Readonly<
  Record<string, ProductLineAssignment>
> = {
  "/architecture": "architecture",
  "/insights": "architecture",
  "/why-archlucid": "architecture",
  "/security/assigned-to-me": "security",
  "/security/public-ip-assessment": "security",
  "/security/remediation-factory": "security",
  "/security/remediation-instances": "security",
  "/security/remediation-patterns": "security",
  "/infrastructure": "security",
  "/infrastructure/snapshots-drift": "security",
  "/infrastructure/drift": "security",
  "/infrastructure/terraform": "security",
  "/infrastructure/diagrams": "security",
  "/infrastructure/diagram-reconcile": "security",
  "/infrastructure/resources": "security",
  "/infrastructure/collection-agent": "security",
  "/infrastructure/declared-connections": "security",
  "/infrastructure/ask": "security",
  "/infrastructure/manual-upload": "security",
  "/infrastructure/extract-upload": "security",
  "/compliance": "security",
  "/compliance/policy-packs": "security",
  "/compliance/standards-and-rules": "security",
  "/compliance/findings": "security",
  "/compliance/audit-evidence": "security",
  "/administration/auth-domains": "both",
  "/administration/identity/sso-wizard": "both",
  "/integrations/itsm/oauth/callback": "both",
  "/integrations/cloud-connections/aws": "architecture",
  "/integrations/cloud-connections/gcp": "architecture",
  "/administration/securenow-first-hour": "security",
  "/administration/securenow-compliance-notes": "security",
  "/administration/securenow-quote-packet": "security",
  "/administration/securenow-self-service": "security",
  "/administration/securenow-return-reasons": "security",
  "/administration/securenow-pilot-decision": "security",
  "/administration/securenow-investigation-effort": "security",
  "/administration/securenow-accessibility": "security",
  "/administration/securenow-scenario-walks": "security",
  "/administration/securenow-pilot-spine": "security",
  "/administration/securenow-reviewer-packet": "security",
  "/administration/securenow-readout-pack": "security",
  "/administration/securenow-sponsor-path": "security",
  "/administration/securenow-accelerator-index": "security",
};

/** Nested URL trees that inherit the parent catalog assignment. */
export const PRODUCT_LINE_NESTED_PREFIXES: readonly string[] = [
  "/architecture",
  "/insights",
  "/governance/infrastructure",
  "/governance/audit-evidence",
  "/governance/remediation-patterns",
  "/governance/remediation-factory",
  "/governance/findings",
  "/governance/policy-packs",
  "/governance/standards-and-rules",
  "/security",
  "/compliance",
  "/compliance/policy-packs",
  "/compliance/standards-and-rules",
  "/compliance/findings",
  "/compliance/audit-evidence",
  "/infrastructure",
  "/infrastructure/snapshots-drift",
  "/infrastructure/drift",
  "/infrastructure/terraform",
  "/infrastructure/diagrams",
  "/infrastructure/diagram-reconcile",
  "/infrastructure/resources",
  "/infrastructure/collection-agent",
  "/infrastructure/declared-connections",
  "/infrastructure/ask",
  "/infrastructure/manual-upload",
  "/infrastructure/extract-upload",
  "/integrations/cloud-connections",
  "/integrations/jira",
  "/integrations/azure-boards",
  "/integrations/servicenow",
  "/integrations/teams",
  "/integrations/slack",
  "/integrations/webhooks",
  "/administration/workspace-settings",
  "/administration/identity-providers",
  "/administration/identity",
  "/administration/auth-domains",
  "/administration/users",
  "/help",
  "/account",
  "/auth",
];

/** Always reachable in every product (account, help, auth). */
export const PRODUCT_LINE_ALWAYS_ALLOWED_PREFIXES: readonly string[] = [
  "/help",
  "/account",
  "/auth",
  "/403",
];

export { INTERNAL_PRODUCT_LINE_PATH } from "@/lib/internal-ops-route-paths";
