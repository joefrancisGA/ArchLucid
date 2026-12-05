import { readFileSync } from "node:fs";
import { join } from "node:path";

import { describe, expect, it } from "vitest";

import {
  ARCHITECTURE_DIAGRAM_NL_PATCH_PROMPT_LABEL,
  ARCHITECTURE_DIAGRAM_VISION_DISABLED_HELPER,
  ARCHITECTURE_DIAGRAM_VISION_INTERPRET_ACTION,
} from "@/lib/architecture/architecture-diagram-copy";
import { VISION_DIAGRAM_HONESTY_LABEL } from "@/lib/architecture/architecture-diagram-vision-ingest-api";
import {
  findArchitectureReviewDiagramInputHonestyViolations,
} from "@/lib/architecture-spine/architecture-review-diagram-input-honesty";

const UI_ROOT = join(process.cwd(), "src");

describe("diagram AI usability honesty (DAU-12)", () => {
  it("uses VisionOptIn-adjacent copy for interpret surfaces", () => {
    const copy = [
      ARCHITECTURE_DIAGRAM_VISION_INTERPRET_ACTION,
      ARCHITECTURE_DIAGRAM_VISION_DISABLED_HELPER,
      VISION_DIAGRAM_HONESTY_LABEL,
      ARCHITECTURE_DIAGRAM_NL_PATCH_PROMPT_LABEL,
    ].join("\n");

    expect(copy).toMatch(/Interpret with AI/i);
    expect(copy).toMatch(/AI interpretation/i);
    expect(copy).toMatch(/structured model/i);
    expect(findArchitectureReviewDiagramInputHonestyViolations(copy)).toHaveLength(0);
  });

  it("does not claim default-on PNG analysis in touched vision panel source", () => {
    const source = readFileSync(
      join(UI_ROOT, "components/architecture/ArchitectureIdentityDeskDiagramSourcesStrip.tsx"),
      "utf8",
    );

    expect(source).toMatch(/useDiagramVisionHostEnabledQuery/);
    expect(source).toMatch(/diagramVisionEnabled/);
    expect(source).not.toMatch(/analyz(e|es|ed) your (PNG|diagram image)/i);
  });
});