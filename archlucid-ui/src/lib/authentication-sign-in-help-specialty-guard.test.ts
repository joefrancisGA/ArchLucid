import { readFileSync } from "node:fs";
import { join } from "node:path";

import { describe, expect, it } from "vitest";

import {
  AUTHENTICATION_SIGN_IN_HELP_PRIMARY_ACTION_TEST_ID,
  AUTHENTICATION_SIGN_IN_HELP_SPECIALTY_ROOT_TEST_ID,
  AUTHENTICATION_SIGN_IN_HELP_SPECIALTY_SOURCE_FILES,
  sourceDeclaresAuthenticationSignInHelpSpecialtyCompanion,
  sourceDispatchesAuthenticationSignInHelpSpecialtyCompanion,
} from "@/lib/authentication-sign-in-help-specialty-guard-surfaces";

function readSpecialtyGuardSource(relativePath: string): string {
  return readFileSync(join(process.cwd(), relativePath), "utf8");
}

describe("authentication-sign-in specialty companion guard (TB-1614)", () => {
  it("lists distinct specialty source files under src/", () => {
    const files = [...AUTHENTICATION_SIGN_IN_HELP_SPECIALTY_SOURCE_FILES];

    expect(files.length).toBe(3);
    expect(new Set(files).size).toBe(files.length);
    expect(files.every((relativePath) => relativePath.startsWith("src/"))).toBe(true);
  });

  it("keeps sign-in help on HelpAuthenticationSignInGuideView with return-to-sign-in CTA chrome", () => {
    const guideViewSource = readSpecialtyGuardSource(AUTHENTICATION_SIGN_IN_HELP_SPECIALTY_SOURCE_FILES[0]!);
    const headerActionsSource = readSpecialtyGuardSource(AUTHENTICATION_SIGN_IN_HELP_SPECIALTY_SOURCE_FILES[1]!);
    const topicPageSource = readSpecialtyGuardSource(AUTHENTICATION_SIGN_IN_HELP_SPECIALTY_SOURCE_FILES[2]!);

    expect(sourceDeclaresAuthenticationSignInHelpSpecialtyCompanion(guideViewSource, headerActionsSource)).toBe(
      true,
    );
    expect(sourceDispatchesAuthenticationSignInHelpSpecialtyCompanion(topicPageSource)).toBe(true);
  });

  it("documents specialty root and primary CTA test ids for reviewers", () => {
    expect(AUTHENTICATION_SIGN_IN_HELP_SPECIALTY_ROOT_TEST_ID).toBe("help-authentication-sign-in-guide");
    expect(AUTHENTICATION_SIGN_IN_HELP_PRIMARY_ACTION_TEST_ID).toBe("help-authentication-sign-in-return");
  });

  it("tracks companion wiring across guide, header, and topic dispatch sources", () => {
    expect(AUTHENTICATION_SIGN_IN_HELP_SPECIALTY_SOURCE_FILES.length).toBeGreaterThanOrEqual(3);
    expect(
      AUTHENTICATION_SIGN_IN_HELP_SPECIALTY_SOURCE_FILES.every((relativePath) => relativePath.endsWith(".tsx")),
    ).toBe(true);
  });
});
