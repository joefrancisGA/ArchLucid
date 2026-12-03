import { describe, expect, it } from "vitest";

import { applyConnectorVisibility } from "@/lib/architecture/architecture-diagram-connector-visibility";

const SVG_NS = "http://www.w3.org/2000/svg";

describe("applyConnectorVisibility", () => {
  it("hides an unselected connector with the same endpoints and a different label", () => {
    const svg = document.createElementNS(SVG_NS, "svg");
    const [selected, unselected] = ["Daily totals", "Batch summary"].map((label) => {
      const edge = document.createElementNS(SVG_NS, "g");
      edge.setAttribute("class", "edge");
      edge.setAttribute("data-from", "billing");
      edge.setAttribute("data-to", "ledger");
      const title = document.createElementNS(SVG_NS, "title");
      title.textContent = label;
      edge.appendChild(title);
      svg.appendChild(edge);
      return edge;
    });

    applyConnectorVisibility(svg, [
      { from: "billing", to: "ledger", label: "Daily totals" },
    ]);

    expect(selected?.classList.contains("diagram-family-hidden")).toBe(false);
    expect(unselected?.classList.contains("diagram-family-hidden")).toBe(true);
    expect(unselected?.style.display).toBe("none");
  });

  it("keeps bundled edges visible when the family filter lists an endpoint pair", () => {
    const svg = document.createElementNS(SVG_NS, "svg");
    const edge = document.createElementNS(SVG_NS, "g");
    edge.setAttribute("class", "edge");
    edge.setAttribute("data-bundle-from", "vault vm");
    edge.setAttribute("data-bundle-to", "vnet-a");
    const title = document.createElementNS(SVG_NS, "title");
    title.textContent = "private endpoint";
    edge.appendChild(title);
    svg.appendChild(edge);

    applyConnectorVisibility(svg, [
      { from: "vault", to: "vnet-a", label: "private endpoint" },
    ]);

    expect(edge.classList.contains("diagram-family-hidden")).toBe(false);
    expect(edge.style.display).not.toBe("none");
  });
});