/** Buyer-facing copy must name the integration kind when using bare "connection" phrasing. */

export type ConnectionCopyViolation = {
  readonly lineNumber: number;
  readonly excerpt: string;
  readonly patternId: string;
};

export type ConnectionCopyAllowlistEntry = {
  readonly fileSuffix: string;
  readonly lineIncludes: string;
  readonly reason: string;
};

/**
 * Present on the same source line as the vague phrase (string literal or template).
 * Diagram / declared / inferred edges are not Tier-2 connectors.
 */
export const CONNECTION_TYPE_DISAMBIGUATION_MARKERS =
  /Azure|AWS|GCP|Google Cloud|Boards|DevOps|ServiceNow|Teams|SCIM|AI connection|customer-provided AI|SAML|OIDC|SSO|Jira|SQL|database|webhook|declared connection|inferred connection|proposed connection|cloud provider|diagram|endpoint|REST|webhook/i;

const VAGUE_CONNECTION_PATTERNS: readonly { readonly id: string; readonly regex: RegExp }[] = [
  { id: "the-connection", regex: /\b[Tt]he connection\b/ },
  { id: "a-connection-is-optional", regex: /\b[Aa] connection is optional\b/ },
  { id: "verify-the-connection", regex: /\b[Vv]erify the connection\b/ },
  { id: "save-the-connection", regex: /\b[Ss]ave the connection\b/ },
  { id: "connection-check-failed", regex: /\b[Cc]onnection check failed\b/ },
  { id: "connection-settings-saved", regex: /\b[Cc]onnection settings are saved\b/ },
  { id: "complete-connection-settings", regex: /\b[Cc]omplete connection settings\b/ },
  { id: "connection-verified-label", regex: /\b[Cc]onnection verified\b/ },
  { id: "wait-for-connection-test", regex: /\b[Ww]ait for the connection test\b/ },
  { id: "connection-is-restored", regex: /\bthe connection is restored\b/i },
  { id: "connection-is-not-ready", regex: /\bthe connection is not ready\b/i },
  { id: "your-cloud-connection", regex: /\b[Yy]our cloud connection\b/ },
  { id: "a-cloud-connection-is", regex: /\b[Aa] cloud connection is\b/ },
];

export const CONNECTION_COPY_GUARD_ALLOWLIST: readonly ConnectionCopyAllowlistEntry[] = [
  {
    fileSuffix: "derive-securenow-collection-setup-input.ts",
    lineIncludes: "The connection list is one row per subscription",
    reason: "Developer comment about API shape, not buyer copy.",
  },
];

function isAllowlisted(filePath: string, line: string): boolean {
  return CONNECTION_COPY_GUARD_ALLOWLIST.some(
    (entry) => filePath.endsWith(entry.fileSuffix) && line.includes(entry.lineIncludes),
  );
}

function shouldScanLine(line: string): boolean {
  const trimmed = line.trim();

  if (trimmed.length === 0) {
    return false;
  }

  if (trimmed.startsWith("//") || trimmed.startsWith("*") || trimmed.startsWith("import ")) {
    return false;
  }

  if (/^\s*(describe|it|expect)\(/.test(trimmed)) {
    return false;
  }

  return true;
}

export function scanLineForVagueConnectionCopy(line: string): readonly string[] {
  if (CONNECTION_TYPE_DISAMBIGUATION_MARKERS.test(line)) {
    return [];
  }

  if (line.includes("${vendor}") && /\bconnection check failed\b/i.test(line)) {
    return [];
  }

  const hits: string[] = [];

  for (const pattern of VAGUE_CONNECTION_PATTERNS) {
    if (pattern.regex.test(line)) {
      hits.push(pattern.id);
    }
  }

  return hits;
}

export function scanFileForVagueConnectionCopy(
  filePath: string,
  content: string,
): readonly ConnectionCopyViolation[] {
  const violations: ConnectionCopyViolation[] = [];
  const lines = content.split(/\r?\n/);

  for (let index = 0; index < lines.length; index += 1) {
    const line = lines[index] ?? "";

    if (!shouldScanLine(line) || isAllowlisted(filePath, line)) {
      continue;
    }

    for (const patternId of scanLineForVagueConnectionCopy(line)) {
      violations.push({
        lineNumber: index + 1,
        excerpt: line.trim().slice(0, 240),
        patternId,
      });
    }
  }

  return violations;
}