import { describe, expect, it } from "vitest";

import { governanceModeVocabulary } from "@/lib/vocabulary/governance-mode-vocabulary";

describe("governanceModeVocabulary", () => {
  it("uses pilot-friendly labels when approval view is off", () => {
    const vocabulary = governanceModeVocabulary(false);

    expect(vocabulary.reviewPlural).toBe("Reviews");
    expect(vocabulary.goldenManifestLabel).toBe("Approved design");
    expect(vocabulary.authorityChainLabel).toBe("Review steps");
    expect(vocabulary.manifestSummaryHeading).toBe("Approved design summary");
  });

  it("uses enterprise governance labels when approval view is on", () => {
    const vocabulary = governanceModeVocabulary(true);

    expect(vocabulary.reviewPlural).toBe("Reviews");
    expect(vocabulary.reviewDetailTitle).toBe("Review detail");
    expect(vocabulary.goldenManifestLabel).toBe("Finalized review record");
    expect(vocabulary.authorityChainLabel).toBe("Authority chain");
    expect(vocabulary.manifestSummaryHeading).toBe("Finalized review record summary");
  });

  it("only toggles enterprise-specific manifest and authority labels", () => {
    const pilot = governanceModeVocabulary(false);
    const enterprise = governanceModeVocabulary(true);

    expect(pilot.reviewSingular).toBe(enterprise.reviewSingular);
    expect(pilot.reviewDetailTitle).toBe(enterprise.reviewDetailTitle);
    expect(pilot.goldenManifestLabel).not.toBe(enterprise.goldenManifestLabel);
    expect(pilot.authorityChainLabel).not.toBe(enterprise.authorityChainLabel);
  });
});
