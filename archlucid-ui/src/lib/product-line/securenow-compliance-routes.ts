import {
  AUDIT_EVIDENCE_LINEAGE_LOOKUP_PATH,
  SECURENOW_AUDIT_EVIDENCE_PATH,
} from "@/lib/audit-evidence-lineage-route";
import {
  GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_PATH,
  GOVERNANCE_FINDINGS_PATH,
  GOVERNANCE_POLICY_PACKS_PATH,
  GOVERNANCE_STANDARDS_AND_RULES_PATH,
  SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH,
  SECURENOW_FINDINGS_PATH,
  SECURENOW_POLICY_PACKS_PATH,
  SECURENOW_STANDARDS_AND_RULES_PATH,
  pathMatchesRoutePrefix,
} from "@/lib/governance/governance-route-paths";
import type { EvidenceSourceLink } from "@/lib/evidence-surface-copy";
import type { ProductLineId } from "@/lib/product-line/product-line-id";

const FINDINGS_QUEUE_EVIDENCE_LABELS = new Set<string>([
  "Findings",
  "Findings queue",
  "Findings tab",
]);

/** Remaps findings, standards, and policy-pack library links on hub Sources strips. */
export function remapHubPolicyAndFindingsEvidenceSources<T extends EvidenceSourceLink>(
  sources: readonly T[],
  productLine: ProductLineId,
): readonly T[] {
  if (productLine === "architecture") {
    return sources;
  }

  const findingsHref = findingsPathForProductLine(productLine);
  const standardsHref = standardsAndRulesPathForProductLine(productLine);
  const packsHref = policyPacksPathForProductLine(productLine);

  return sources.map((source) => {
    if (FINDINGS_QUEUE_EVIDENCE_LABELS.has(source.label)) {
      return { ...source, href: findingsHref };
    }

    if (source.label === "Standards & rules" || source.label === "Standards and rules") {
      return { ...source, href: standardsHref };
    }

    if (source.label === "Policy pack library" || source.label === "Policy packs") {
      return { ...source, href: packsHref };
    }

    return source;
  });
}

export function remapEvidenceSourceFindingsQueueHref<T extends EvidenceSourceLink>(
  sources: readonly T[],
  productLine: ProductLineId,
): readonly T[] {
  if (productLine === "architecture") {
    return sources;
  }

  const findingsHref = findingsPathForProductLine(productLine);

  return sources.map((source) => {
    if (!FINDINGS_QUEUE_EVIDENCE_LABELS.has(source.label)) {
      return source;
    }

    return { ...source, href: findingsHref };
  });
}

function splitPathQueryAndHashSuffix(pathname: string): { readonly bare: string; readonly suffix: string } {
  const hashIndex = pathname.indexOf("#");
  const beforeHash = hashIndex >= 0 ? pathname.slice(0, hashIndex) : pathname;
  const hashSuffix = hashIndex >= 0 ? pathname.slice(hashIndex) : "";

  const queryIndex = beforeHash.indexOf("?");
  const bare = queryIndex >= 0 ? beforeHash.slice(0, queryIndex) : beforeHash;
  const querySuffix = queryIndex >= 0 ? beforeHash.slice(queryIndex) : "";

  return { bare, suffix: `${querySuffix}${hashSuffix}` };
}

function barePathname(pathname: string | null | undefined): string | null {
  if (pathname === null || pathname === undefined) {
    return null;
  }

  return splitPathQueryAndHashSuffix(pathname).bare;
}

/** Product-line canonical operator route for the policy packs hub. */
export function policyPacksPathForProductLine(productLine: ProductLineId): string {
  if (productLine === "security") {
    return SECURENOW_POLICY_PACKS_PATH;
  }

  return GOVERNANCE_POLICY_PACKS_PATH;
}

/** Product-line canonical operator route for a policy pack detail page. */
export function policyPackDetailPathForProductLine(productLine: ProductLineId, policyPackId: string): string {
  const trimmedId = policyPackId.trim();

  return `${policyPacksPathForProductLine(productLine)}/${encodeURIComponent(trimmedId)}`;
}

/** Product-line canonical operator route for standards and rules. */
export function standardsAndRulesPathForProductLine(productLine: ProductLineId): string {
  if (productLine === "security") {
    return SECURENOW_STANDARDS_AND_RULES_PATH;
  }

  return GOVERNANCE_STANDARDS_AND_RULES_PATH;
}

/** Product-line canonical operator route for the tenant findings queue. */
export function findingsPathForProductLine(productLine: ProductLineId): string {
  if (productLine === "security") {
    return SECURENOW_FINDINGS_PATH;
  }

  return GOVERNANCE_FINDINGS_PATH;
}

/** Product-line canonical operator route for assigned-to-me findings. */
export function assignedToMeFindingsPathForProductLine(productLine: ProductLineId): string {
  if (productLine === "security") {
    return SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH;
  }

  return GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_PATH;
}

/** Preserves query strings and hash fragments when remapping governance hub paths for SecureNow. */
export function remapGovernanceOperatorHref(href: string, productLine: ProductLineId): string {
  if (productLine === "architecture") {
    return href;
  }

  const hashIndex = href.indexOf("#");
  const beforeHash = hashIndex >= 0 ? href.slice(0, hashIndex) : href;
  const hashSuffix = hashIndex >= 0 ? href.slice(hashIndex) : "";

  const queryIndex = beforeHash.indexOf("?");
  const path = queryIndex >= 0 ? beforeHash.slice(0, queryIndex) : beforeHash;
  const querySuffix = queryIndex >= 0 ? beforeHash.slice(queryIndex) : "";
  const suffix = `${querySuffix}${hashSuffix}`;

  if (path === GOVERNANCE_FINDINGS_PATH) {
    return `${findingsPathForProductLine(productLine)}${suffix}`;
  }

  if (path === GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_PATH) {
    return `${assignedToMeFindingsPathForProductLine(productLine)}${suffix}`;
  }

  if (path === GOVERNANCE_POLICY_PACKS_PATH) {
    return `${policyPacksPathForProductLine(productLine)}${suffix}`;
  }

  if (path === GOVERNANCE_STANDARDS_AND_RULES_PATH) {
    return `${standardsAndRulesPathForProductLine(productLine)}${suffix}`;
  }

  return href;
}

/** Product-line canonical operator route for audit evidence lookup. */
export function auditEvidencePathForProductLine(productLine: ProductLineId): string {
  if (productLine === "security") {
    return SECURENOW_AUDIT_EVIDENCE_PATH;
  }

  return AUDIT_EVIDENCE_LINEAGE_LOOKUP_PATH;
}

export function isPolicyPacksRoutePath(pathname: string | null | undefined): boolean {
  const bare = barePathname(pathname);

  if (bare === null) {
    return false;
  }

  return pathMatchesRoutePrefix(bare, GOVERNANCE_POLICY_PACKS_PATH)
    || pathMatchesRoutePrefix(bare, SECURENOW_POLICY_PACKS_PATH);
}

export function isStandardsAndRulesRoutePath(pathname: string | null | undefined): boolean {
  const bare = barePathname(pathname);

  if (bare === null) {
    return false;
  }

  return pathMatchesRoutePrefix(bare, GOVERNANCE_STANDARDS_AND_RULES_PATH)
    || pathMatchesRoutePrefix(bare, SECURENOW_STANDARDS_AND_RULES_PATH);
}

export function isFindingsRoutePath(pathname: string | null | undefined): boolean {
  const bare = barePathname(pathname);

  if (bare === null) {
    return false;
  }

  return bare === GOVERNANCE_FINDINGS_PATH
    || bare === SECURENOW_FINDINGS_PATH
    || bare.startsWith(`${GOVERNANCE_FINDINGS_PATH}/`)
    || bare.startsWith(`${SECURENOW_FINDINGS_PATH}/`);
}

export function isAuditEvidenceLookupRoutePath(pathname: string | null | undefined): boolean {
  const bare = barePathname(pathname);

  if (bare === null) {
    return false;
  }

  return pathMatchesRoutePrefix(bare, AUDIT_EVIDENCE_LINEAGE_LOOKUP_PATH)
    || pathMatchesRoutePrefix(bare, SECURENOW_AUDIT_EVIDENCE_PATH);
}

/** Hub path for policy pack detail links when the current page is already a packs route. */
export function policyPacksHubPathFromPathname(pathname: string | null | undefined): string {
  const bare = barePathname(pathname);

  if (bare !== null && pathMatchesRoutePrefix(bare, SECURENOW_POLICY_PACKS_PATH)) {
    return SECURENOW_POLICY_PACKS_PATH;
  }

  return GOVERNANCE_POLICY_PACKS_PATH;
}

/**
 * Pack id when pathname is a one-segment policy-pack detail route in either product namespace.
 * Query strings and hash fragments are ignored so bookmarks and announcer titles stay on the pack.
 */
export function policyPackIdFromPathname(pathname: string | null | undefined): string | null {
  const bare = barePathname(pathname);

  if (bare === null || bare.length === 0) {
    return null;
  }

  const hubs: readonly string[] = [SECURENOW_POLICY_PACKS_PATH, GOVERNANCE_POLICY_PACKS_PATH];

  for (const hub of hubs) {
    if (!pathMatchesRoutePrefix(bare, hub) || bare === hub) {
      continue;
    }

    const rest = bare.slice(hub.length);

    if (!rest.startsWith("/")) {
      continue;
    }

    const id = rest.slice(1);

    if (id.length === 0 || id.includes("/")) {
      continue;
    }

    return id;
  }

  return null;
}

/** Policy packs hub for client handoffs: pathname wins on pack routes; otherwise product line. */
export function resolvePolicyPacksHubPath(
  pathname: string | null | undefined,
  productLine: ProductLineId,
): string {
  if (isPolicyPacksRoutePath(pathname)) {
    return policyPacksHubPathFromPathname(pathname);
  }

  return policyPacksPathForProductLine(productLine);
}

/**
 * SecureNow assigned-to-me lives at `/security/assigned-to-me`, not under `/compliance/findings`.
 * Returns the suffix after that queue path, or null when the path is a different route.
 */
function assignedToMeFindingsSuffix(bare: string): string | null {
  if (
    bare === GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_PATH
    || bare.startsWith(`${GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_PATH}/`)
  ) {
    return bare.slice(GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_PATH.length);
  }

  if (
    bare === SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH
    || bare.startsWith(`${SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH}/`)
  ) {
    return bare.slice(SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH.length);
  }

  return null;
}

/**
 * Findings queue pathname for client URL sync: preserves query strings and remaps
 * cross-namespace bookmarks to the active product line.
 */
export function findingsQueuePathFromPathname(
  pathname: string | null | undefined,
  productLine: ProductLineId,
): string {
  if (pathname === null || pathname === undefined || pathname.length === 0) {
    return findingsPathForProductLine(productLine);
  }

  const { bare, suffix: querySuffix } = splitPathQueryAndHashSuffix(pathname);
  const assignedToMeSuffix = assignedToMeFindingsSuffix(bare);

  if (assignedToMeSuffix !== null) {
    return `${assignedToMeFindingsPathForProductLine(productLine)}${assignedToMeSuffix}${querySuffix}`;
  }

  if (!isFindingsRoutePath(bare)) {
    return findingsPathForProductLine(productLine);
  }

  if (productLine === "security") {
    if (bare === GOVERNANCE_FINDINGS_PATH || bare.startsWith(`${GOVERNANCE_FINDINGS_PATH}/`)) {
      const rest = bare.slice(GOVERNANCE_FINDINGS_PATH.length);

      return `${SECURENOW_FINDINGS_PATH}${rest}${querySuffix}`;
    }
  } else if (bare === SECURENOW_FINDINGS_PATH || bare.startsWith(`${SECURENOW_FINDINGS_PATH}/`)) {
    const rest = bare.slice(SECURENOW_FINDINGS_PATH.length);

    return `${GOVERNANCE_FINDINGS_PATH}${rest}${querySuffix}`;
  }

  return pathname;
}