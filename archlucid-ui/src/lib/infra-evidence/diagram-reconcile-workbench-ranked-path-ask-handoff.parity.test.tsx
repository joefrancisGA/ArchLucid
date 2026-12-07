import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { RemediationFactoryRankedPathAskHandoff } from "@/components/remediation-factory/RemediationFactoryRankedPathAskHandoff";
import {
  DIAGRAM_RECONCILE_WORKBENCH_RANKED_PATH_ASK_HANDOFF_LABEL,
  DIAGRAM_RECONCILE_WORKBENCH_RANKED_PATH_ASK_SCOPE_LINE,
} from "@/lib/infra-evidence/diagram-reconcile-workbench-ranked-path-ask-handoff-copy";

describe("diagram-reconcile ranked path ask handoff parity", () => {
  const snapshotId = "11111111-1111-1111-1111-111111111111";
  const pathId = "22222222-2222-2222-2222-222222222222";

  it("reuses remediation factory handoff with diagram-reconcile copy and test id", () => {
    render(
      <RemediationFactoryRankedPathAskHandoff
        testId="infra-diagram-reconcile-ranked-path-ask-handoff"
        snapshotId={snapshotId}
        securityEvidencePathId={pathId}
        scopeLine={DIAGRAM_RECONCILE_WORKBENCH_RANKED_PATH_ASK_SCOPE_LINE}
        linkLabel={DIAGRAM_RECONCILE_WORKBENCH_RANKED_PATH_ASK_HANDOFF_LABEL}
        hubTab="remediation"
      />,
    );

    expect(screen.getByTestId("infra-diagram-reconcile-ranked-path-ask-handoff-discipline")).toHaveTextContent(
      DIAGRAM_RECONCILE_WORKBENCH_RANKED_PATH_ASK_SCOPE_LINE,
    );
    expect(screen.getByTestId("infra-diagram-reconcile-ranked-path-ask-handoff-link")).toHaveAttribute(
      "href",
      expect.stringContaining(`snapshotId=${snapshotId}`),
    );
    expect(screen.getByTestId("infra-diagram-reconcile-ranked-path-ask-handoff-link")).toHaveAttribute(
      "href",
      expect.stringContaining(`securityEvidencePathId=${pathId}`),
    );
  });
});