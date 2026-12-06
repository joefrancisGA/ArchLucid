"use client";

import { useQuery } from "@tanstack/react-query";
import dynamic from "next/dynamic";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import type { OperatorScopeQueryKey } from "@/lib/operator/operator-scope-query-key";

import { fetchFreeArchitectureDiagram } from "./public-ip-assessment-api";

const ArchitectureDiagramViewer = dynamic(
  () => import("@/components/architecture/ArchitectureDiagramViewer").then((module) => module.ArchitectureDiagramViewer),
  { ssr: false },
);

export function FreeArchitectureDiagramView({ snapshotId, scopeKey, hasCaptureGaps }: {
  readonly snapshotId: string;
  readonly scopeKey: OperatorScopeQueryKey;
  readonly hasCaptureGaps: boolean;
}) {
  const [opened, setOpened] = useState(false);

  return (
    <section className="space-y-2" aria-label="Recorded architecture">
      <Button type="button" variant="outline" aria-expanded={opened} onClick={() => setOpened(!opened)}>
        {opened ? "Hide recorded architecture" : "View recorded architecture"}
      </Button>
      {opened ? <OpenedDiagram snapshotId={snapshotId} scopeKey={scopeKey} hasCaptureGaps={hasCaptureGaps} /> : null}
    </section>
  );
}

function OpenedDiagram({ snapshotId, scopeKey, hasCaptureGaps }: {
  readonly snapshotId: string;
  readonly scopeKey: OperatorScopeQueryKey;
  readonly hasCaptureGaps: boolean;
}) {
  const diagram = useQuery({
    queryKey: ["securenow-free-architecture-diagram", scopeKey, snapshotId],
    queryFn: ({ signal }) => fetchFreeArchitectureDiagram(snapshotId, signal),
    retry: false,
    staleTime: 0,
    gcTime: 0,
  });

  return (
    <>
      <p className={OPERATOR_TYPOGRAPHY.helper}>
        Shows resources and connections recorded in this snapshot under the standard visibility rules. Live reachability was not tested.
        {hasCaptureGaps ? " This snapshot has capture gaps; resources or connections may be missing." : null}
      </p>
      {diagram.isPending ? <p role="status">Loading architecture diagram…</p> : null}
      {diagram.isError ? (
        <div className="space-y-2">
          <p role="alert">The architecture diagram is unavailable for this snapshot and scope.</p>
          <Button type="button" variant="outline" disabled={diagram.isFetching} onClick={() => void diagram.refetch()}>
            Retry diagram
          </Button>
        </div>
      ) : diagram.data !== undefined ? (
        <ArchitectureDiagramViewer
          mermaidSource={diagram.data}
          textAlternative="Architecture recorded in the selected Azure inventory snapshot. Missing resources and links require further evidence."
          viewportAriaLabel="Recorded inventory architecture"
          fullscreenTitle="Recorded architecture"
        />
      ) : null}
    </>
  );
}
