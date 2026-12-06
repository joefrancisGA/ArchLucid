import { fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { renderMarketingAccessibilityMarkdownTable } from "@/components/marketing/MarketingAccessibilityMarkdownTables";

const navigation = vi.hoisted(() => ({
  search: new URLSearchParams(),
  router: { replace: vi.fn() },
}));
vi.mock("next/navigation", () => ({
  usePathname: () => "/help/caiq-sig-response",
  useSearchParams: () => navigation.search,
  useRouter: () => navigation.router,
}));

const evidence = Array.from({ length: 45 }, (_, index) => `word-${index + 1}`).join(" ");
const table = () => renderMarketingAccessibilityMarkdownTable({
  key: 1,
  tableLines: [
    "| Control ID | Evidence |",
    "| --- | --- |",
    `| CAIQ-01 | ${evidence} |`,
    `| CAIQ-02 | ${evidence} |`,
  ],
  isPrivacy: false,
  isHelp: true,
  isCaiqSigResponse: true,
  isSecurityTrustHelp: false,
  isReviewGuideHelp: false,
  tableCaptionProp: "Questionnaire reference",
  privacyTableOrdinal: 0,
  helpTableOrdinal: 1,
  currentPartLabel: "CAIQ Lite",
  currentSectionTitle: "Controls",
  currentSubsectionTitle: "",
  tableTextClass: "",
  renderOptions: { linkMode: "help" },
});

describe("CAIQ/SIG evidence row disclosures", () => {
  beforeEach(() => {
    navigation.search = new URLSearchParams("mode=details");
    navigation.router.replace.mockClear();
  });

  it("restores only the row whose evidence link was selected", () => {
    const { rerender } = render(table());
    const details = (key: string) =>
      screen.getByRole("row", { name: new RegExp(key) }).querySelector("details");
    const first = details("CAIQ-01");
    const second = details("CAIQ-02");
    expect(first).not.toHaveAttribute("open");
    expect(second).not.toHaveAttribute("open");

    const secondSummary = second!.querySelector("summary")!;
    fireEvent.click(secondSummary);
    fireEvent(second!, new Event("toggle"));

    expect(navigation.router.replace).toHaveBeenCalledTimes(1);
    navigation.search = new URL(navigation.router.replace.mock.lastCall?.[0], "https://example.test").searchParams;
    expect(navigation.search.get("mode")).toBe("details");
    rerender(table());

    expect(first).not.toHaveAttribute("open");
    expect(second).toHaveAttribute("open");
  });
});
