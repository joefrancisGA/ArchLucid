"use client";

import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens-shell-typography";
import {
  SECURITY_EVIDENCE_PATH_AUTHORITY_WITHHOLD_NOTICE,
  shouldSuppressAuthoritativeExposureClaims,
} from "@/lib/security-evidence-path-authority-display";
import type { AttackerSecurityStatePathAuthority } from "@/lib/security-evidence-path-types";
import { cn } from "@/lib/utils";

export function SecurityEvidencePathAuthorityNotice(props: {
  readonly authority: AttackerSecurityStatePathAuthority | null | undefined;
  readonly testId?: string;
}) {
  if (!shouldSuppressAuthoritativeExposureClaims(props.authority)) {
    return null;
  }

  return (
    <p
      className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
      data-testid={props.testId ?? "security-evidence-path-authority-withhold"}
    >
      {SECURITY_EVIDENCE_PATH_AUTHORITY_WITHHOLD_NOTICE}
    </p>
  );
}