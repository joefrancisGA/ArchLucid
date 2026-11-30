import { describe, expect, it } from "vitest";

import { COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-pipeline-incomplete-not-load-failure-copy";
import { OPERATIONAL_DEPENDENCY_COVERAGE_ASSESSMENT_MISSING_NOT_LOAD_FAILURE_LINE } from "@/lib/infra-evidence/operational-dependency-coverage-assessment-missing-not-load-failure-copy";
import { OPERATIONAL_DEPENDENCY_COVERAGE_REPORT_EXPORT_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/infra-evidence/operational-dependency-coverage-report-export-empty-not-load-failure-copy";

describe("score lift round166 light-desk batch honesty", () => {
  it("keeps dependency assess-missing, report export empty, and compare verdict pipeline guardrails", () => {
    expect(OPERATIONAL_DEPENDENCY_COVERAGE_ASSESSMENT_MISSING_NOT_LOAD_FAILURE_LINE).toMatch(/not proof the API failed/i);
    expect(OPERATIONAL_DEPENDENCY_COVERAGE_REPORT_EXPORT_EMPTY_NOT_LOAD_FAILURE_LINE).toMatch(/downloadable report markdown/i);
    expect(COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE).toMatch(/not Complete/i);
  });
});