"use client";

import { useCallback, useState } from "react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { traceArchitectureDiagramVisiblePath } from "@/lib/architecture/trace-architecture-diagram-visible-path";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import type { DiagramConnectorVisibilitySelection } from "@/lib/architecture/architecture-diagram-connector-visibility";
import type { DiagramVisiblePathResult } from "@/lib/infra-evidence/diagram-visible-path-finder";
import { DIAGRAM_VISIBLE_PATH_EMPTY_STATUS } from "@/lib/infra-evidence/trace-infra-evidence-diagram-visible-path";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type ArchitectureDiagramPathTraceState = {
  readonly path: DiagramVisiblePathResult;
  readonly connectors: readonly DiagramConnectorVisibilitySelection[];
} | null;

type ArchitectureDiagramPathTraceControlsProps = {
  readonly model: ArchitectureDiagramModel;
  readonly onTraceChange: (trace: ArchitectureDiagramPathTraceState) => void;
};

export function ArchitectureDiagramPathTraceControls(
  props: ArchitectureDiagramPathTraceControlsProps,
): React.JSX.Element {
  const [fromValue, setFromValue] = useState("");
  const [toValue, setToValue] = useState("");
  const [statusLine, setStatusLine] = useState<string | null>(null);

  const runTrace = useCallback(() => {
    const traced = traceArchitectureDiagramVisiblePath(props.model, fromValue, toValue);

    if (traced.kind === "missing-endpoint") {
      setStatusLine("Start or end component was not found on this review diagram model.");
      props.onTraceChange(null);
      return;
    }

    if (traced.kind === "no-path") {
      setStatusLine(DIAGRAM_VISIBLE_PATH_EMPTY_STATUS);
      props.onTraceChange(null);
      return;
    }

    setStatusLine(null);
    props.onTraceChange({ path: traced.path, connectors: traced.connectors });
  }, [fromValue, props, toValue]);

  return (
    <section className="flex flex-col gap-2" data-testid="architecture-diagram-path-trace-controls">
      <div className="flex flex-wrap items-end gap-3">
        <div className="flex min-w-[12rem] flex-col gap-1">
          <Label htmlFor="architecture-diagram-path-from">From</Label>
          <Input
            id="architecture-diagram-path-from"
            value={fromValue}
            onChange={(event) => {
              setFromValue(event.target.value);
            }}
          />
        </div>
        <div className="flex min-w-[12rem] flex-col gap-1">
          <Label htmlFor="architecture-diagram-path-to">To</Label>
          <Input
            id="architecture-diagram-path-to"
            value={toValue}
            onChange={(event) => {
              setToValue(event.target.value);
            }}
          />
        </div>
        <Button type="button" size="sm" variant="primary" onClick={runTrace}>
          Trace path
        </Button>
      </div>
      {statusLine != null ? (
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} role="status">
          {statusLine}
        </p>
      ) : null}
    </section>
  );
}