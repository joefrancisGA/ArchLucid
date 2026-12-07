import type { EvidenceSourceLink } from "@/lib/evidence-surface-copy";
import { hubSecondaryFollowUpsIntro } from "@/lib/evidence-orientation/hub-secondary-follow-ups";
import { buildCustomPolicyPackQuoteHref } from "@/lib/marketing-custom-policy-pack-authoring";
import { inAppHelpHref } from "@/lib/product-documentation-registry";
import {
  ARCHLUCID_PROCUREMENT_EVIDENCE_MAP_HREF,
  ARCHLUCID_PROCUREMENT_EVIDENCE_MAP_LABEL,
} from "@/lib/product-line/archlucid-procurement-trust-copy";
import {
  PROCUREMENT_AL_EVAL_ANCHOR_HREF,
  PROCUREMENT_SN_EVAL_ANCHOR_HREF,
} from "@/lib/procurement/procurement-evidence-map-anchors";

export const PROCUREMENT_HELP_CANONICAL_PATH = "/help/procurement" as const;

export const PROCUREMENT_HELP_TOPIC_LABEL = "How procurement FAQ works" as const;

/** Matches `**Last reviewed:** 2026-07-29` in BUYER_SECURITY_PROCUREMENT_PACKET.md. */
export const PROCUREMENT_HELP_LAST_REVIEWED = "2026-07-29" as const;

export const PROCUREMENT_HELP_LAST_REVIEWED_LABEL = `Last reviewed ${PROCUREMENT_HELP_LAST_REVIEWED}` as const;

/** NDA-gated diligence materials and pack requests. */
export const PROCUREMENT_HELP_NDA_REQUEST_HREF = "/administration/security-trust" as const;

/** Sales-led quotes, references, and enterprise packaging. */
export const PROCUREMENT_HELP_SALES_CONTACT_HREF = "/pricing" as const;

export const PROCUREMENT_HELP_CUSTOM_POLICY_PACK_QUOTE_HREF =
  buildCustomPolicyPackQuoteHref("pricing-quote-request");

export const PROCUREMENT_HELP_LEAD =
  "Buyer-safe answers for InfoSec questionnaires, resilience reviews, and enterprise procurement.";

export const PROCUREMENT_HELP_CLAIM_DISCIPLINE_HEADING = "What this guide does not cover" as const;

export const PROCUREMENT_HELP_CLAIM_DISCIPLINE =
  "This Procurement FAQ helps buyers and architects with common security questions — help orientation only. It is not a CPA-issued SOC 2 report, a published third-party pen-test report, or an audit export from your workspace. Open Assurance status, Trust Center, or Security & Trust when you need live assurance pages or NDA request paths.";

export const PROCUREMENT_HELP_SOURCES_INTRO =
  "Use these follow-ups when procurement FAQ vocabulary turns into assurance hubs, isolation depth, or contract templates.";

export const PROCUREMENT_HELP_ORIENTATION_SOURCES_INTRO = hubSecondaryFollowUpsIntro(
  "procurement FAQ vocabulary turns into assurance hubs, isolation depth, or contract templates",
);

export const PROCUREMENT_HELP_FOLLOW_UPS_TITLE = "Where to go next" as const;

export const PROCUREMENT_HELP_CLAIM_HEADING_ID = "help-procurement-claim-discipline-heading" as const;

/** Operator Sources — no self-href to `/help/procurement`. */
export const PROCUREMENT_HELP_SOURCES: readonly EvidenceSourceLink[] = [
  { label: "Assurance status", href: "/assurance-status" },
  { label: "Trust Center", href: "/trust" },
  { label: "Security and trust help", href: inAppHelpHref("security-trust") },
  { label: "DPA template", href: inAppHelpHref("dpa-template") },
  { label: "Settings Security & Trust", href: "/administration/security-trust" },
  { label: "ArchLucid AL-EVAL acceptance", href: PROCUREMENT_AL_EVAL_ANCHOR_HREF },
  { label: "SecureNow SN-EVAL acceptance", href: PROCUREMENT_SN_EVAL_ANCHOR_HREF },
  { label: ARCHLUCID_PROCUREMENT_EVIDENCE_MAP_LABEL, href: ARCHLUCID_PROCUREMENT_EVIDENCE_MAP_HREF },
] as const;

export type ProcurementHelpDiligenceCta = {
  readonly label: string;
  readonly href: string;
  readonly description: string;
  readonly testId: string;
};

/** First-viewport diligence ladder for `/help/procurement` (TB-1256). */
export const PROCUREMENT_HELP_DILIGENCE_PRIMARY_CTAS: readonly ProcurementHelpDiligenceCta[] = [
  {
    label: "Trust Center",
    href: "/trust",
    description: "Public assurance downloads and diligence contact paths.",
    testId: "procurement-help-diligence-trust-center",
  },
  {
    label: "Security and trust help",
    href: inAppHelpHref("security-trust"),
    description: "Assurance ladder, data handling, and procurement orientation.",
    testId: "procurement-help-diligence-security-trust-help",
  },
  {
    label: "DPA template",
    href: inAppHelpHref("dpa-template"),
    description: "Negotiation template for counsel — not a countersigned agreement.",
    testId: "procurement-help-diligence-dpa-template",
  },
  {
    label: "Subprocessors",
    href: inAppHelpHref("subprocessors"),
    description: "Current sub-processor list and objection commitments.",
    testId: "procurement-help-diligence-subprocessors",
  },
] as const;

export const PROCUREMENT_HELP_DILIGENCE_SECONDARY_CTAS: readonly ProcurementHelpDiligenceCta[] = [
  {
    label: "Request materials under NDA",
    href: PROCUREMENT_HELP_NDA_REQUEST_HREF,
    description: "Settings Security & Trust — NDA-gated diligence pack requests.",
    testId: "procurement-help-diligence-nda-request",
  },
  {
    label: "Contact sales for procurement pack",
    href: PROCUREMENT_HELP_SALES_CONTACT_HREF,
    description: "Sales-led quotes, references, and enterprise packaging.",
    testId: "procurement-help-diligence-sales-contact",
  },
  {
    label: "ArchLucid AL-EVAL acceptance",
    href: PROCUREMENT_AL_EVAL_ANCHOR_HREF,
    description: "Quote-only AL-EVAL order acceptance on pricing — not live checkout.",
    testId: "procurement-help-diligence-al-eval",
  },
  {
    label: "SecureNow SN-EVAL acceptance",
    href: PROCUREMENT_SN_EVAL_ANCHOR_HREF,
    description: "Quote-only SN-EVAL order acceptance on the signed-in quote packet — beta remains NO_GO.",
    testId: "procurement-help-diligence-sn-eval",
  },
] as const;
