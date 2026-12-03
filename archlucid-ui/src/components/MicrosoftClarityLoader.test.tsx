import { fireEvent, render } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";

import { MARKETING_ANALYTICS_CONSENT_STORAGE_KEY } from "@/lib/marketing-analytics-consent";
import { MicrosoftClarityLoader } from "./MicrosoftClarityLoader";

const claritySrc = "https://www.clarity.ms/tag/test-project";
const clarityScripts = () => Array.from(document.scripts).filter((script) => script.src === claritySrc);

describe("MicrosoftClarityLoader", () => {
  afterEach(() => {
    localStorage.removeItem(MARKETING_ANALYTICS_CONSENT_STORAGE_KEY);
    for (const script of clarityScripts()) script.remove();
    document.getElementById("test-existing-script")?.remove();
  });

  it("adds no script before explicit consent", () => {
    render(<MicrosoftClarityLoader projectId="test-project" />);

    expect(clarityScripts()).toHaveLength(0);
  });

  it("inserts the consented script without needing an existing script anchor", () => {
    localStorage.setItem(MARKETING_ANALYTICS_CONSENT_STORAGE_KEY, "granted");
    render(<MicrosoftClarityLoader projectId="test-project" />);

    expect(clarityScripts()).toHaveLength(1);
    expect(clarityScripts()[0]?.async).toBe(true);
  });

  it("does not insert it again while the first script is still loading", () => {
    const existingScript = document.createElement("script");
    existingScript.type = "application/json";
    existingScript.id = "test-existing-script";
    document.head.append(existingScript);
    const signal = () => fireEvent(window, new Event("archlucid-marketing-consent-changed"));
    render(<MicrosoftClarityLoader projectId="test-project" />);
    localStorage.setItem(MARKETING_ANALYTICS_CONSENT_STORAGE_KEY, "granted");

    signal();
    expect(clarityScripts()).toHaveLength(1);
    signal();

    expect(clarityScripts()).toHaveLength(1);
  });
});
