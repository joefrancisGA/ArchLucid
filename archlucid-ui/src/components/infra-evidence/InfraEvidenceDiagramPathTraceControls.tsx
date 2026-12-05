"use client";

import { useCallback, useState } from "react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  DIAGRAM_PATH_ENDPOINT_AMBIGUOUS_STATUS,
  DIAGRAM_PATH_ENDPOINT_MISSING_STATUS,
  DIAGRAM_VISIBLE_PATH_EMPTY_STATUS,
  traceInfraEvidenceDiagramVisiblePath,
} from "@/lib/infra-evidence/trace-infra-evidence-diagram-visible-path";
import type { InfraEvidenceMermaidOutline } from "@/lib/infra-evidence/parse-infra-evidence-mermaid-outline";
import type { DiagramConnectorVisibilitySelection } from "@/lib/architecture/architecture-diagram-connector-visibility";
import type { DiagramVisiblePathResult } from "@/lib/infra-evidence/diagram-visible-path-finder";
import { cn } from "@/lib/utils";

export type InfraEvidenceDiagramPathTraceState = {
  readonly path: DiagramVisiblePathResult;
  readonly connectors: readonly DiagramConnectorVisibilitySelection[];
} | null;

type InfraEvidenceDiagramPathTraceControlsProps = {
  readonly outline: InfraEvidenceMermaidOutline | null;
  readonly initialFrom?: string;
  readonly initialTo?: string;
  readonly onTraceChange: (trace: InfraEvidenceDiagramPathTraceState) => void;
};

export function InfraEvidenceDiagramPathTraceControls(
  props: InfraEvidenceDiagramPathTraceControlsProps,
): React.JSX.Element {
  const [fromValue, setFromValue] = useState(props.initialFrom ?? "");
  const [toValue, setToValue] = useState(props.initialTo ?? "");
  const [statusLine, setStatusLine] = useState<string | null>(null);

  const runTrace = useCallback(() => {
    if (props.outline == null) {
      setStatusLine(DIAGRAM_PATH_ENDPOINT_MISSING_STATUS);
      props.onTraceChange(null);
      return;
    }

    const traced = traceInfraEvidenceDiagramVisiblePath(props.outline, fromValue, toValue);

    if (traced.kind === "ambiguous-endpoint") {
      setStatusLine(DIAGRAM_PATH_ENDPOINT_AMBIGUOUS_STATUS);
      props.onTraceChange(null);
      return;
    }

    if (traced.kind === "missing-endpoint") {
      setStatusLine(DIAGRAM_PATH_ENDPOINT_MISSING_STATUS);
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

  const clearTrace = useCallback(() => {
    setStatusLine(null);
    props.onTraceChange(null);
  }, [props]);

  return (
    <section
      className="flex flex-col gap-2"
      data-testid="infra-diagrams-path-trace-controls"
      aria-label="Trace visible path"
    >
      <div className="flex flex-wrap items-end gap-3">
        <div className="flex min-w-[12rem] flex-col gap-1">
          <Label htmlFor="infra-diagrams-path-from">From</Label>
          <Input
            id="infra-diagrams-path-from"
            value={fromValue}
            onChange={(event) => {
              setFromValue(event.target.value);
            }}
            placeholder="Resource label or node id"
            data-testid="infra-diagrams-path-from-input"
          />
        </div>
        <div className="flex min-w-[12rem] flex-col gap-1">
          <Label htmlFor="infra-diagrams-path-to">To</Label>
          <Input
            id="infra-diagrams-path-to"
            value={toValue}
            onChange={(event) => {
              setToValue(event.target.value);
            }}
            placeholder="Resource label or node id"
            data-testid="infra-diagrams-path-to-input"
          />
        </div>
        <Button type="button" size="sm" variant="primary" onClick={runTrace} data-testid="infra-diagrams-path-trace-submit">
          Trace path
        </Button>
        <Button type="button" size="sm" variant="outline" onClick={clearTrace} data-testid="infra-diagrams-path-trace-clear">
          Clear
        </Button>
      </div>
      {statusLine != null ? (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          role="status"
          aria-live="polite"
          data-testid="infra-diagrams-path-trace-status"
        >
          {statusLine}
        </p>
      ) : null}
    </section>
  );
}