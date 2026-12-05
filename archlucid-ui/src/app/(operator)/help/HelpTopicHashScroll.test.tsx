import { render } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

vi.mock("next/navigation", () => ({
  usePathname: () => "/help/first-architecture-review",
  useRouter: () => ({ replace: vi.fn(), push: vi.fn() }),
  useSearchParams: () => new URLSearchParams(),
}));

import { HelpTopicHashScroll } from "@/app/(operator)/help/HelpTopicHashScroll";

describe("HelpTopicHashScroll", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    window.location.hash = "";
    document.body.innerHTML = "";
  });

  it("uses a non-animated scroll for readers who prefer reduced motion", async () => {
    const matchMedia = vi.fn().mockReturnValue({ matches: true });
    vi.stubGlobal("matchMedia", matchMedia);
    const heading = document.createElement("h2");
    heading.id = "reduced-motion-target";
    heading.scrollIntoView = vi.fn();
    heading.focus = vi.fn();
    document.body.appendChild(heading);
    window.history.replaceState(null, "", "/help/first-architecture-review#reduced-motion-target");

    render(<HelpTopicHashScroll />);

    await vi.waitFor(() => {
      expect(heading.scrollIntoView).toHaveBeenCalledWith({ behavior: "auto", block: "start" });
      expect(heading.focus).toHaveBeenCalledWith({ preventScroll: true });
    });
    expect(matchMedia).toHaveBeenCalledWith("(prefers-reduced-motion: reduce)");
  });

  it("opens section details and moves focus before scrolling to a hash target (TB-1043)", async () => {
    const scrollIntoView = vi.fn();
    const focus = vi.fn();
    window.location.hash = "#cloud-connectors-optional";

    const section = document.createElement("section");
    const heading = document.createElement("h2");
    heading.id = "cloud-connectors-optional";
    heading.scrollIntoView = scrollIntoView;
    heading.focus = focus;
    const details = document.createElement("details");
    details.open = false;
    details.appendChild(document.createElement("summary"));
    section.appendChild(heading);
    section.appendChild(details);
    document.body.appendChild(section);

    render(<HelpTopicHashScroll />);

    await vi.waitFor(() => {
      expect(details.open).toBe(true);
      expect(scrollIntoView).toHaveBeenCalled();
      expect(heading.getAttribute("tabindex")).toBe("-1");
      expect(focus).toHaveBeenCalledWith({ preventScroll: true });
    });
  });

  it("does not scroll or focus a superseded hash after its details have opened", () => {
    const frames = new Map<number, FrameRequestCallback>();
    let frameId = 0;
    vi.spyOn(window, "requestAnimationFrame").mockImplementation((callback) => {
      frames.set(++frameId, callback);
      return frameId;
    });
    vi.spyOn(window, "cancelAnimationFrame").mockImplementation((id) => {
      frames.delete(id);
    });

    const flushFrame = () => {
      const batch = [...frames.values()];
      frames.clear();
      for (const callback of batch) callback(0);
    };

    const first = document.createElement("h2");
    first.id = "first-topic";
    first.scrollIntoView = vi.fn();
    first.focus = vi.fn();
    const next = document.createElement("h2");
    next.id = "next-topic";
    next.scrollIntoView = vi.fn();
    next.focus = vi.fn();
    document.body.append(first, next);

    window.history.replaceState(null, "", "/help/first-architecture-review#first-topic");
    render(<HelpTopicHashScroll />);
    flushFrame();

    window.history.replaceState(null, "", "/help/first-architecture-review#next-topic");
    window.dispatchEvent(new HashChangeEvent("hashchange"));
    flushFrame();
    flushFrame();

    expect(first.scrollIntoView).not.toHaveBeenCalled();
    expect(first.focus).not.toHaveBeenCalled();
    expect(next.scrollIntoView).toHaveBeenCalledExactlyOnceWith({ behavior: "smooth", block: "start" });
    expect(next.focus).toHaveBeenCalledExactlyOnceWith({ preventScroll: true });
  });
});
