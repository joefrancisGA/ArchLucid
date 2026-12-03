import { renderHook } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";

import {
  focusAdjacentRemediationFactoryRow,
  REMEDIATION_FACTORY_ROW_ATTR,
  useRemediationFactoryShortcuts,
} from "@/hooks/useRemediationFactoryShortcuts";
import { dispatchCommandPaletteHandlerAction } from "@/lib/command-palette-handler-actions";

describe("focusAdjacentRemediationFactoryRow", () => {
  afterEach(() => {
    document.body.innerHTML = "";
  });

  it("wraps from the focused last row instead of moving from a stale anchor", () => {
    const first = document.createElement("div");
    const last = document.createElement("div");
    first.setAttribute(REMEDIATION_FACTORY_ROW_ATTR, "row-1");
    last.setAttribute(REMEDIATION_FACTORY_ROW_ATTR, "row-2");
    first.tabIndex = 0;
    last.tabIndex = 0;
    document.body.append(first, last);
    last.focus();

    expect(focusAdjacentRemediationFactoryRow(1, "row-1")).toBe("row-1");
    expect(document.activeElement).toBe(first);
  });

  it("advances from the navigation anchor when focus moved to inspect", () => {
    document.body.innerHTML = `
      <div ${REMEDIATION_FACTORY_ROW_ATTR}="row-1" tabindex="0"></div>
      <div ${REMEDIATION_FACTORY_ROW_ATTR}="row-2" tabindex="0"></div>
      <div ${REMEDIATION_FACTORY_ROW_ATTR}="row-3" tabindex="0"></div>
      <section tabindex="-1" id="inspect-panel">inspect</section>
    `;

    document.getElementById("inspect-panel")?.focus();

    const nextId = focusAdjacentRemediationFactoryRow(1, "row-1");

    expect(nextId).toBe("row-2");
    expect(document.activeElement?.getAttribute(REMEDIATION_FACTORY_ROW_ATTR)).toBe("row-2");
  });

  it("walks backward from the anchor without jumping to the last row first", () => {
    document.body.innerHTML = `
      <div ${REMEDIATION_FACTORY_ROW_ATTR}="row-1" tabindex="0"></div>
      <div ${REMEDIATION_FACTORY_ROW_ATTR}="row-2" tabindex="0"></div>
      <section tabindex="-1" id="inspect-panel">inspect</section>
    `;

    document.getElementById("inspect-panel")?.focus();

    const prevId = focusAdjacentRemediationFactoryRow(-1, "row-2");

    expect(prevId).toBe("row-1");
  });
});


describe("remediation factory palette focus moves", () => {
  it("opens evidence and returns to the queue from the palette", () => {
    let evidenceCalls = 0;
    let queueCalls = 0;

    renderHook(() =>
      useRemediationFactoryShortcuts({
        getNavigationAnchorRowId: () => null,
        onSelectRowId: () => undefined,
        onFocusInspect: () => undefined,
        onFocusEvidence: () => {
          evidenceCalls += 1;
        },
        onReturnToQueue: () => {
          queueCalls += 1;
        },
        onExplainScore: () => undefined,
        explainEnabled: false,
      }),
    );

    dispatchCommandPaletteHandlerAction("action-remediation-factory-open-evidence");
    dispatchCommandPaletteHandlerAction("action-remediation-factory-return-to-queue");

    expect(evidenceCalls).toBe(1);
    expect(queueCalls).toBe(1);
  });
});
