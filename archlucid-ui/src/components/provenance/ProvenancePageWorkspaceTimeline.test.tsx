import { fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { PROVENANCE_TIMELINE_TECHNICAL_KIND_REFERENCE_ID_PARAM as disclosureParam } from "@/lib/provenance/provenance-timeline-technical-kind-disclosure-url";
import type { ArchitectureRunProvenanceGraph } from "@/types/architecture-provenance";
import { ProvenancePageWorkspaceTimeline } from "./ProvenancePageWorkspaceTimeline";

const navigation = vi.hoisted(() => ({
  path: "/architecture/reviews/example/provenance",
  replace: vi.fn(),
  search: new URLSearchParams(),
}));
vi.mock("next/navigation", () => ({
  usePathname: () => navigation.path,
  useRouter: () => ({ replace: navigation.replace }),
  useSearchParams: () => navigation.search,
}));
vi.mock("@/components/ProvenanceReferenceLink", () => ({ ProvenanceReferenceLink: () => null }));

const timestamp = "2026-12-01T10:00:00Z";
const firstId = `${timestamp}-runCreated-Opened`;
const secondId = `${timestamp}-runCompleted-Completed`;
const graph: ArchitectureRunProvenanceGraph = {
  runId: "example",
  nodes: [],
  edges: [],
  timeline: [
    { timestampUtc: timestamp, kind: "runCreated", label: "Opened" },
    { timestampUtc: timestamp, kind: "runCompleted", label: "Completed" },
  ],
  traceabilityGaps: [],
};

function renderTimeline() {
  return render(<ProvenancePageWorkspaceTimeline runId="example" reviewPathname={navigation.path} graph={graph} viewMode="timeline" onSelectNode={vi.fn()} />);
}

describe("ProvenancePageWorkspaceTimeline", () => {
  beforeEach(() => {
    navigation.replace.mockClear();
    navigation.search = new URLSearchParams({ view: "timeline", [disclosureParam]: firstId });
    window.history.replaceState(null, "", `${navigation.path}#prov-timeline`);
  });

  it("switches the technical row without letting the previous row's native toggle overwrite the link", () => {
    renderTimeline();
    const [first, second] = screen.getAllByText("Technical event kind");
    expect(first.closest("details")).toHaveAttribute("open");

    fireEvent.click(second);
    expect(first.closest("details")).not.toHaveAttribute("open");
    expect(second.closest("details")).toHaveAttribute("open");

    fireEvent(first.closest("details")!, new Event("toggle"));
    fireEvent(second.closest("details")!, new Event("toggle"));

    const nextSearch = new URLSearchParams({ view: "timeline", [disclosureParam]: secondId });
    expect(navigation.replace).toHaveBeenCalledExactlyOnceWith(
      `${navigation.path}?${nextSearch}#prov-timeline`, { scroll: false },
    );
    expect(second.closest("details")).toHaveAttribute("open");
  });

  it("ignores native toggles caused by applying an incoming link, and closes explicitly on click", () => {
    renderTimeline();
    const [first] = screen.getAllByText("Technical event kind");
    fireEvent(first.closest("details")!, new Event("toggle"));
    expect(navigation.replace).not.toHaveBeenCalled();

    fireEvent.click(first);
    expect(first.closest("details")).not.toHaveAttribute("open");
    expect(navigation.replace).toHaveBeenCalledExactlyOnceWith(
      `${navigation.path}?view=timeline#prov-timeline`, { scroll: false },
    );
  });
});
