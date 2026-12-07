import { SECURENOW_INFRASTRUCTURE_EXTRACT_UPLOAD_PATH } from "@/lib/governance/governance-infrastructure-route-paths";
import type { ProductLineId } from "@/lib/product-line/product-line-id";
import {
  cloudConnectionsHelpSubtitleForProductLine,
  isSecureNowProductLine,
} from "@/lib/product-line/securenow-cloud-platform-policy";
import { inAppHelpHref } from "@/lib/product-documentation-registry";
import { extractorUploadConstraints } from "@/lib/usability/extractor-upload-constraints";

export const CLOUD_CONNECTIONS_HELP_PATH = "/help/cloud-connections" as const;

export const CLOUD_CONNECTIONS_HELP_PAGE_TITLE = "Cloud connections";

export const CLOUD_CONNECTIONS_HELP_PAGE_SUBTITLE =
  "Optional Azure, AWS, and GCP connectors for read-only evidence — or run evidence-only reviews without any cloud connector.";

export function cloudConnectionsHelpPageSubtitle(productLineId: ProductLineId = "architecture"): string {
  return cloudConnectionsHelpSubtitleForProductLine(productLineId);
}

export const CLOUD_CONNECTIONS_HELP_PAGE_INTRO =
  "Cloud connectors are optional and read-only. Pick a tier below when you need provider inventory in a review — or skip connectors entirely and attach other evidence.";

export const CLOUD_CONNECTIONS_HELP_START_HERE_CARD_TITLE = "Start with an evidence-only review" as const;

export const CLOUD_CONNECTIONS_HELP_START_HERE_HELPER = CLOUD_CONNECTIONS_HELP_PAGE_INTRO;

/** Header claim-discipline strip — procurement must not treat connector setup as assurance evidence. */
export const CLOUD_CONNECTIONS_HELP_CLAIM_DISCIPLINE_HEADING = "What this guide does not cover";

export const CLOUD_CONNECTIONS_HELP_CLAIM_DISCIPLINE =
  "This guide explains optional read-only cloud connectors and how to pick an evidence tier for architecture reviews — not where procurement goes for finalized review record citations.";

export const CLOUD_CONNECTIONS_HELP_ORIENTATION_ID = "about-this-guide" as const;

export const CLOUD_CONNECTIONS_HELP_ORIENTATION_TITLE = "About this guide" as const;

export const CLOUD_CONNECTIONS_HELP_ORIENTATION_LEAD =
  "This guide explains optional read-only cloud connectors and how to pick an evidence tier for architecture reviews.";

export const CLOUD_CONNECTIONS_HELP_ORIENTATION_BOUNDARY_BEFORE_LINKS =
  "It is not where procurement goes for finalized review record citations. Open";

export const CLOUD_CONNECTIONS_HELP_ORIENTATION_BOUNDARY_AFTER_LINKS =
  "before treating setup guidance as assurance evidence.";

export const CLOUD_CONNECTIONS_HELP_ACTION_PANEL_ID = "where-to-go-next" as const;

export const CLOUD_CONNECTIONS_HELP_ACTION_PANEL_TITLE = "Where to go next" as const;

export const CLOUD_CONNECTIONS_HELP_ACTION_PANEL_INTRO =
  "Use these follow-ups when connector setup needs the live hub, a provider secure-connect guide, or assurance status.";

export const CLOUD_CONNECTIONS_HELP_RELATED_TOPICS_HEADING = "Related topics" as const;

export const CLOUD_CONNECTIONS_HELP_CHOOSE_PLATFORM_TITLE = "Choose your cloud platform" as const;

export const CLOUD_CONNECTIONS_HELP_UPLOAD_REQUIREMENTS_ID = "upload-requirements" as const;
export const CLOUD_CONNECTIONS_HELP_UPLOAD_REQUIREMENTS_TITLE = "Inventory ZIP upload requirements" as const;
export const CLOUD_CONNECTIONS_HELP_UPLOAD_REQUIREMENTS_INTRO =
  "Use these requirements when preparing a cloud inventory package for upload." as const;

export function cloudConnectionsHelpUploadRequirements(productLineId: ProductLineId = "architecture") {
  return extractorUploadConstraints("azure", undefined, productLineId);
}

export const CLOUD_CONNECTIONS_HELP_SCHEDULED_AGENT = {
  title: "Scheduled agent",
  eyebrow: "Recommended",
  useWhen:
    "Deploy an Azure Automation runbook or Function timer in your subscription. It collects read-only inventory and uploads the ZIP on a cadence — no command line or UI pull. ArchLucid never receives long-lived credentials in your cloud account.",
} as const;

export const CLOUD_CONNECTIONS_HELP_TIER_1 = {
  title: "Tier 1 · Upload inventory",
  eyebrow: "Pilot",
  useWhen:
    "Run packaging scripts from your ArchLucid distribution, then upload the inventory ZIP from the New architecture review wizard when you need a one-time package.",
} as const;

export const CLOUD_CONNECTIONS_HELP_TIER_2 = {
  title: "Tier 2 · Cloud-connected pull",
  eyebrow: "Optional",
  useWhen:
    "Federated read-only roles in Azure, AWS, or GCP when you want ArchLucid to poll inventory on a schedule without storing access keys in tenant configuration on the primary federated path.",
} as const;

export const SECURENOW_CLOUD_CONNECTIONS_HELP_TIER_2 = {
  title: CLOUD_CONNECTIONS_HELP_TIER_2.title,
  eyebrow: CLOUD_CONNECTIONS_HELP_TIER_2.eyebrow,
  useWhen:
    "Federated read-only Azure roles when you want SecureNow to poll inventory on a schedule without storing access keys in tenant configuration on the primary federated path.",
} as const;

export function cloudConnectionsHelpTier2(productLineId: ProductLineId = "architecture") {
  if (isSecureNowProductLine(productLineId)) {
    return SECURENOW_CLOUD_CONNECTIONS_HELP_TIER_2;
  }

  return CLOUD_CONNECTIONS_HELP_TIER_2;
}

export const CLOUD_CONNECTIONS_HELP_PACKAGING_SCRIPTS = [
  "Get-ArchLucidAzurePackage.ps1",
  "Get-ArchLucidAwsPackage.ps1",
  "Get-ArchLucidGcpPackage.ps1",
] as const;

export const SECURENOW_CLOUD_CONNECTIONS_HELP_PACKAGING_SCRIPTS = [
  "Get-ArchLucidAzurePackage.ps1",
] as const;

export function cloudConnectionsHelpPackagingScripts(
  productLineId: ProductLineId = "architecture",
): readonly string[] {
  if (isSecureNowProductLine(productLineId)) {
    return SECURENOW_CLOUD_CONNECTIONS_HELP_PACKAGING_SCRIPTS;
  }

  return CLOUD_CONNECTIONS_HELP_PACKAGING_SCRIPTS;
}

/** Wizard shows download/run commands for packaging scripts — not `/help/cli-usage` (product .NET CLI). */
export const CLOUD_CONNECTIONS_HELP_PACKAGING_SCRIPTS_HINT =
  "These scripts ship with your ArchLucid distribution. Download and run commands for each platform live in";

export type CloudConnectionsProviderScopeRow = {
  readonly platform: string;
  readonly identityModel: string;
  readonly roleOrScope: string;
  readonly scopeUnit: string;
  readonly guideHref: string;
  readonly guideLabel: string;
};

export const CLOUD_CONNECTIONS_HELP_PROVIDER_SCOPE_ROWS: readonly CloudConnectionsProviderScopeRow[] = [
  {
    platform: "Azure",
    identityModel: "Workload identity federation",
    roleOrScope: "Reader + Cost Management Reader",
    scopeUnit: "Subscription",
    guideHref: inAppHelpHref("cloud-connections-azure"),
    guideLabel: "Connect Azure securely",
  },
  {
    platform: "AWS",
    identityModel: "OIDC web identity federation",
    roleOrScope: "Read-only IAM role (Resource Explorer)",
    scopeUnit: "AWS account",
    guideHref: inAppHelpHref("cloud-connections-aws"),
    guideLabel: "Connect AWS securely",
  },
  {
    platform: "GCP",
    identityModel: "Workload Identity Federation",
    roleOrScope: "Cloud Asset Viewer",
    scopeUnit: "GCP project",
    guideHref: inAppHelpHref("cloud-connections-gcp"),
    guideLabel: "Connect GCP securely",
  },
] as const;

export type CloudConnectionsHelpFollowUpLink = {
  readonly label: string;
  readonly href: string;
  readonly kind: "product" | "help";
};

export const CLOUD_CONNECTIONS_HELP_PRIMARY_ACTIONS = {
  startEvidenceOnlyReview: {
    label: "New architecture review",
    href: "/architecture/reviews/new",
  },
  openHub: { label: "Open cloud connections", href: "/integrations/cloud-connections" },
} as const;

export function cloudConnectionsHelpProviderScopeRows(
  productLineId: ProductLineId = "architecture",
): readonly CloudConnectionsProviderScopeRow[] {
  if (!isSecureNowProductLine(productLineId)) {
    return CLOUD_CONNECTIONS_HELP_PROVIDER_SCOPE_ROWS;
  }

  return CLOUD_CONNECTIONS_HELP_PROVIDER_SCOPE_ROWS.filter((row) => row.platform === "Azure");
}

export function cloudConnectionsHelpFollowUpLinks(
  productLineId: ProductLineId = "architecture",
): readonly CloudConnectionsHelpFollowUpLink[] {
  return [
    {
      label: CLOUD_CONNECTIONS_HELP_PRIMARY_ACTIONS.openHub.label,
      href: CLOUD_CONNECTIONS_HELP_PRIMARY_ACTIONS.openHub.href,
      kind: "product",
    },
    ...cloudConnectionsHelpProviderScopeRows(productLineId).map((row) => ({
      label: row.guideLabel,
      href: row.guideHref,
      kind: "help" as const,
    })),
    { label: "Assurance status", href: "/assurance-status", kind: "product" },
  ];
}

export const CLOUD_CONNECTIONS_HELP_FOLLOW_UP_LINKS: readonly CloudConnectionsHelpFollowUpLink[] =
  cloudConnectionsHelpFollowUpLinks("architecture");

export const SECURENOW_CLOUD_CONNECTIONS_HELP_PAGE_INTRO =
  "Azure connectors are optional and read-only. Pick a tier below when you need provider inventory in SecureNow — or upload a validated inventory ZIP without a connector.";

export const SECURENOW_CLOUD_CONNECTIONS_HELP_START_HERE_CARD_TITLE = "Start with inventory ZIP upload" as const;

export const SECURENOW_CLOUD_CONNECTIONS_HELP_CLAIM_DISCIPLINE =
  "This guide explains optional read-only Azure connectors and inventory ZIP intake for SecureNow — not where procurement goes for audit lineage citations.";

export const SECURENOW_CLOUD_CONNECTIONS_HELP_ORIENTATION_LEAD =
  "This guide explains optional read-only Azure connectors and how to pick an evidence tier for cloud inventory scans.";

export const SECURENOW_CLOUD_CONNECTIONS_HELP_SCHEDULED_AGENT = {
  title: CLOUD_CONNECTIONS_HELP_SCHEDULED_AGENT.title,
  eyebrow: CLOUD_CONNECTIONS_HELP_SCHEDULED_AGENT.eyebrow,
  useWhen:
    "Deploy an Azure Automation runbook or Function timer in your subscription. It collects read-only inventory and uploads the ZIP on a cadence — no command line or UI pull. SecureNow never receives long-lived credentials in your cloud account.",
} as const;

export const SECURENOW_CLOUD_CONNECTIONS_HELP_TIER_1 = {
  title: "Tier 1 · Upload inventory",
  eyebrow: "Pilot",
  useWhen:
    "Run packaging scripts from your SecureNow distribution, then upload the inventory ZIP from Extract and upload when you need a one-time package.",
} as const;

export const SECURENOW_CLOUD_CONNECTIONS_HELP_PRIMARY_ACTIONS = {
  openExtractUpload: {
    label: "Extract and upload",
    href: SECURENOW_INFRASTRUCTURE_EXTRACT_UPLOAD_PATH,
  },
  openHub: { label: "Open Azure connections", href: "/integrations/cloud-connections" },
} as const;

export function cloudConnectionsHelpPageIntro(productLineId: ProductLineId = "architecture"): string {
  return isSecureNowProductLine(productLineId)
    ? SECURENOW_CLOUD_CONNECTIONS_HELP_PAGE_INTRO
    : CLOUD_CONNECTIONS_HELP_PAGE_INTRO;
}

export function cloudConnectionsHelpStartHereCardTitle(productLineId: ProductLineId = "architecture"): string {
  return isSecureNowProductLine(productLineId)
    ? SECURENOW_CLOUD_CONNECTIONS_HELP_START_HERE_CARD_TITLE
    : CLOUD_CONNECTIONS_HELP_START_HERE_CARD_TITLE;
}

export function cloudConnectionsHelpClaimDiscipline(productLineId: ProductLineId = "architecture"): string {
  return isSecureNowProductLine(productLineId)
    ? SECURENOW_CLOUD_CONNECTIONS_HELP_CLAIM_DISCIPLINE
    : CLOUD_CONNECTIONS_HELP_CLAIM_DISCIPLINE;
}

export function cloudConnectionsHelpOrientationLead(productLineId: ProductLineId = "architecture"): string {
  return isSecureNowProductLine(productLineId)
    ? SECURENOW_CLOUD_CONNECTIONS_HELP_ORIENTATION_LEAD
    : CLOUD_CONNECTIONS_HELP_ORIENTATION_LEAD;
}

export function cloudConnectionsHelpScheduledAgent(productLineId: ProductLineId = "architecture") {
  if (isSecureNowProductLine(productLineId)) {
    return SECURENOW_CLOUD_CONNECTIONS_HELP_SCHEDULED_AGENT;
  }

  return CLOUD_CONNECTIONS_HELP_SCHEDULED_AGENT;
}

export function cloudConnectionsHelpTier1(productLineId: ProductLineId = "architecture") {
  return isSecureNowProductLine(productLineId)
    ? SECURENOW_CLOUD_CONNECTIONS_HELP_TIER_1
    : CLOUD_CONNECTIONS_HELP_TIER_1;
}

export function cloudConnectionsHelpPrimaryActions(productLineId: ProductLineId = "architecture") {
  return isSecureNowProductLine(productLineId)
    ? SECURENOW_CLOUD_CONNECTIONS_HELP_PRIMARY_ACTIONS
    : CLOUD_CONNECTIONS_HELP_PRIMARY_ACTIONS;
}

export function cloudConnectionsHelpPrimaryCta(productLineId: ProductLineId = "architecture") {
  if (isSecureNowProductLine(productLineId)) {
    return SECURENOW_CLOUD_CONNECTIONS_HELP_PRIMARY_ACTIONS.openExtractUpload;
  }

  return CLOUD_CONNECTIONS_HELP_PRIMARY_ACTIONS.startEvidenceOnlyReview;
}

/** Operator Sources — no self-href to `/help/cloud-connections`. */
export const CLOUD_CONNECTIONS_HELP_SOURCES: readonly CloudConnectionsHelpFollowUpLink[] = [
  { label: "Cloud connections hub", href: "/integrations/cloud-connections", kind: "product" },
  { label: "Assurance status", href: "/assurance-status", kind: "product" },
  { label: "Getting started", href: inAppHelpHref("getting-started"), kind: "help" },
  {
    label: "How ArchLucid works",
    href: inAppHelpHref("getting-started", "how-archlucid-works"),
    kind: "help",
  },
] as const;

export const SECURENOW_CLOUD_CONNECTIONS_HELP_SOURCES: readonly CloudConnectionsHelpFollowUpLink[] = [
  { label: "Azure connections hub", href: "/integrations/cloud-connections", kind: "product" },
  { label: "Extract and upload", href: SECURENOW_INFRASTRUCTURE_EXTRACT_UPLOAD_PATH, kind: "product" },
  { label: "Connect Azure securely", href: inAppHelpHref("cloud-connections-azure"), kind: "help" },
  { label: "Getting started", href: inAppHelpHref("getting-started"), kind: "help" },
] as const;

export const SECURENOW_CLOUD_CONNECTIONS_HELP_ACTION_PANEL_INTRO =
  "Use these follow-ups when connector setup needs the Azure hub, federation help, or inventory ZIP intake.";

export const CLOUD_CONNECTIONS_HELP_SOURCES_INTRO = CLOUD_CONNECTIONS_HELP_ACTION_PANEL_INTRO;

export function resolveCloudConnectionsHelpSourcesIntro(productLineId: ProductLineId = "architecture"): string {
  return isSecureNowProductLine(productLineId)
    ? SECURENOW_CLOUD_CONNECTIONS_HELP_ACTION_PANEL_INTRO
    : CLOUD_CONNECTIONS_HELP_ACTION_PANEL_INTRO;
}

export function resolveCloudConnectionsHelpSources(
  productLineId: ProductLineId = "architecture",
): readonly CloudConnectionsHelpFollowUpLink[] {
  return isSecureNowProductLine(productLineId) ? SECURENOW_CLOUD_CONNECTIONS_HELP_SOURCES : CLOUD_CONNECTIONS_HELP_SOURCES;
}
