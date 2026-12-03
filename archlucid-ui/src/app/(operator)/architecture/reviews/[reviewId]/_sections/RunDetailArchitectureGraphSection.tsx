import { cn } from "@/lib/utils";
import Link from "next/link";
import type { ReactElement } from "react";

import { ArchitectureGraphViewer } from "@/components/ArchitectureGraphViewer";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader } from "@/components/ui/card";
import { OPERATOR_SHORT_HELPER_MEASURE_CLASS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { runDetailSectionHeadingClass } from "./run-detail-section-heading";

type RunDetailArchitectureGraphSectionProps = {
  readonly runId: string;
  readonly buyerPolishedArtifactTable: boolean;
  readonly anchorRunCreatedUtc: string;
  readonly graphHistoryMinCreatedUtc: string;
  readonly disableTemporalBrowsing: boolean;
  readonly contradictionAlternatives?: readonly string[];
};

export function RunDetailArchitectureGraphSection(
  props: RunDetailArchitectureGraphSectionProps,
): ReactElement {
  const { runId, buyerPolishedArtifactTable, anchorRunCreatedUtc, graphHistoryMinCreatedUtc, disableTemporalBrowsing } =
    props;

  return (
    <section id="architecture-graph" className="scroll-mt-24">
      <Card>
        <CardHeader>
          <h3 className={runDetailSectionHeadingClass}>
            {buyerPolishedArtifactTable ? "Evidence graph" : "Architecture graph"}
          </h3>
          <CardDescription>
            {buyerPolishedArtifactTable ? (
              <>
                Interactive traceability lives on the dedicated evidence graph page so this package view stays fast during
                walkthroughs. Use it for finding drill-down, milestone nodes, and exports.
              </>
            ) : (
              <>
                Component and relationship view derived from the architecture graph API for this review (read-only on this
                page). Open the graph explorer for review-trail layouts, filters, and exports.
              </>
            )}
          </CardDescription>
        </CardHeader>
        <CardContent>
          {buyerPolishedArtifactTable ? (
            <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
              <p className={cn("m-0 text-al-text-primary", OPERATOR_SHORT_HELPER_MEASURE_CLASS, OPERATOR_TYPOGRAPHY.body)}>
                This package view does not embed the architecture graph. Open the evidence graph to browse nodes for this review. That is not a statement that a graph snapshot is missing.
              </p>
              <Button type="button" variant="default" size="sm" asChild>
                <Link href={`/insights/evidence-graph?runId=${encodeURIComponent(runId)}`}>Open evidence graph</Link>
              </Button>
            </div>
          ) : (
            <ArchitectureGraphViewer
              runId={runId}
              anchorRunCreatedUtc={anchorRunCreatedUtc}
              graphHistoryMinCreatedUtc={graphHistoryMinCreatedUtc}
              disableTemporalBrowsing={disableTemporalBrowsing}
              contradictionAlternatives={props.contradictionAlternatives}
            />
          )}
        </CardContent>
      </Card>
    </section>
  );
}
