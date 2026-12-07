"use client";

import type { ReactElement } from "react";

import { Button } from "@/components/ui/button";
import { useEvidenceContradictionEngineeringCaseLink } from "@/lib/findings/use-evidence-contradiction-engineering-case-link";

export type EvidenceContradictionEngineeringCaseLinkProps = {
  readonly runId: string;
  readonly findingId: string;
  readonly className?: string;
};

export function EvidenceContradictionEngineeringCaseLink(
  props: EvidenceContradictionEngineeringCaseLinkProps,
): ReactElement | null {
  const runId = props.runId.trim();
  const findingId = props.findingId.trim();

  if (runId.length === 0 || findingId.length === 0) {
    return null;
  }

  const { href } = useEvidenceContradictionEngineeringCaseLink(runId, findingId);

  if (href === null) {
    return null;
  }

  return (
    <Button variant="outline" size="sm" className={props.className ?? "mt-2"} asChild>
      <a href={href} rel="noreferrer" target="_blank">
        Open engineering case impacts
      </a>
    </Button>
  );
}