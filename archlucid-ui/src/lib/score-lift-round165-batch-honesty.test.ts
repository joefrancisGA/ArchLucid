import { describe, expect, it } from "vitest";

import { COMPARE_RUN_PICKER_FINALIZED_DISCIPLINE_LINE } from "@/lib/architecture/compare-run-picker-finalized-discipline-copy";
import { OPERATIONAL_DEPENDENCY_COVERAGE_EMPTY_TARGETS_NOT_LOAD_FAILURE_LINE } from "@/lib/infra-evidence/operational-dependency-coverage-empty-targets-not-load-failure-copy";
import { OPERATIONAL_DEPENDENCY_COVERAGE_UNAVAILABLE_NOT_LOAD_FAILURE_LINE } from "@/lib/infra-evidence/operational-dependency-coverage-unavailable-not-load-failure-copy";

describe("score lift round165 light-desk batch honesty", () => {
  it("keeps operational dependency and compare picker finalized discipline guardrails", () => {
    expect(OPERATIONAL_DEPENDENCY_COVERAGE_UNAVAILABLE_NOT_LOAD_FAILURE_LINE).toMatch(/not the same as an empty dependency graph/i);
    expect(OPERATIONAL_DEPENDENCY_COVERAGE_EMPTY_TARGETS_NOT_LOAD_FAILURE_LINE).toMatch(/evidence gap/i);
    expect(COMPARE_RUN_PICKER_FINALIZED_DISCIPLINE_LINE).toMatch(/cannot authoritatively drive compare deltas/i);
  });
});