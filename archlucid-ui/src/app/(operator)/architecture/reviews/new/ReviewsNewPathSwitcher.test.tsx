import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { notifyExternalStoreListeners } from "@/testing/search-params-url-sync-harness";

const pathSwitcherUrlHarness = vi.hoisted(() => {
  const listeners = new Set<() => void>();
  const state = { query: "" };
  const committedHrefs: string[] = [];

  return {
    state,
    committedHrefs,
    subscribe(listener: () => void): () => void {
      listeners.add(listener);

      return () => {
        listeners.delete(listener);
      };
    },
    applyHref(href: string): void {
      committedHrefs.push(href);

      try {
        const url = new URL(href, "http://localhost/");
        state.query = url.search.startsWith("?") ? url.search.slice(1) : url.search;
        window.history.replaceState(null, "", url.pathname + url.search + url.hash);
      } catch {
        const qIndex = href.indexOf("?");
        state.query = qIndex >= 0 ? href.slice(qIndex + 1) : "";
      }

      notifyExternalStoreListeners(listeners);
    },
    reset(): void {
      state.query = "";
      committedHrefs.length = 0;
      window.history.replaceState(null, "", "/architecture/reviews/new");
    },
  };
});

function seedReviewsNewSearchParams(query: string): void {
  pathSwitcherUrlHarness.applyHref(
    query.length > 0 ? `/architecture/reviews/new?${query}` : "/architecture/reviews/new",
  );
}

function expectNavigationCommitted(pathSubstring: string): void {
  expect(pathSwitcherUrlHarness.committedHrefs.some((href) => href.includes(pathSubstring))).toBe(true);
}

vi.mock("@/lib/navigation/replace-if-href-changed", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/navigation/replace-if-href-changed")>();

  return {
    ...actual,
    readWindowLocationSearch: () => pathSwitcherUrlHarness.state.query,
    commitHrefIfChanged: (href: string, _options?: { readonly notify?: boolean }) => {
      pathSwitcherUrlHarness.applyHref(href);

      return true;
    },
  };
});

const replace = vi.fn();

vi.mock("next/navigation", async (importOriginal) => {
  const actual = await importOriginal<typeof import("next/navigation")>();
  const { useSyncExternalStore } = await import("react");
  return {
    ...actual,
    useSearchParams: () => {
      const query = useSyncExternalStore(
        pathSwitcherUrlHarness.subscribe,
        () => pathSwitcherUrlHarness.state.query,
        () => pathSwitcherUrlHarness.state.query,
      );

      return new URLSearchParams(query);
    },
    usePathname: () => "/architecture/reviews/new",
    useRouter: () => ({ replace }),
    redirect: vi.fn(),
    permanentRedirect: vi.fn(),
    notFound: vi.fn(),
  };
});

const useCorePilotCommitContextQuery = vi.fn();

vi.mock("@/hooks/use-core-pilot-commit-context-query", () => ({
  useCorePilotCommitContextQuery: () => useCorePilotCommitContextQuery(),
}));

vi.mock("./FirstPilotIntakeWizard", () => ({
  FirstPilotIntakeWizard: () => <div data-testid="first-pilot-intake-wizard-stub">First pilot wizard</div>,
}));

vi.mock("./SocraticIntakeWizard", () => ({
  SocraticIntakeWizard: () => <div data-testid="socratic-intake-wizard-stub">Socratic wizard</div>,
}));

vi.mock("./NewRunWizardClient", () => ({
  NewRunWizardClient: () => <div data-testid="new-run-wizard-stub">Detailed wizard</div>,
}));

vi.mock("./ReviewsNewOwnEvidenceStart", () => ({
  ReviewsNewOwnEvidenceStart: () => <div data-testid="reviews-new-own-evidence-start" />,
}));

import { REVIEWS_NEW_PATH_HINTS } from "@/lib/reviews-new-path-copy";

import { ReviewsNewPathSwitcher } from "./ReviewsNewPathSwitcher";

describe("ReviewsNewPathSwitcher (first-run tenant)", () => {
  beforeEach(() => {
    window.localStorage.clear();
    pathSwitcherUrlHarness.reset();
    seedReviewsNewSearchParams("");
    replace.mockClear();
    useCorePilotCommitContextQuery.mockReturnValue({
      isPending: false,
      data: { hasCommittedManifest: false, firstCommittedRunId: null, latestRunId: null },
    });
  });

  it("leads with the create-review form and offers accelerator packs below it (TB-2136)", async () => {
    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-job-chooser-section")).toBeInTheDocument();
    });

    expect(screen.getByTestId("reviews-new-specimen-preview")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-new-specimen-preview-primary-cta")).toHaveAttribute(
      "href",
      "/architecture/reviews/customer-intake-modernization?reviewTab=review-package",
    );
    expect(screen.getByTestId("reviews-new-primary-path-layout")).toBeInTheDocument();
    expect(screen.queryByText(/Expected outputs:/i)).toBeNull();
    expect(screen.getByTestId("reviews-new-more-intake-options")).toBeInTheDocument();
    expect(screen.getByTestId("new-review-sample-escape")).toBeInTheDocument();
    expect(screen.queryByTestId("reviews-new-path-toggle")).toBeNull();
    expect(screen.queryByTestId("reviews-new-path-hint")).toBeNull();

    const ownEvidence = screen.getByTestId("reviews-new-own-evidence-start");
    const packs = screen.getByTestId("reviews-new-job-chooser-section");

    expect(ownEvidence.compareDocumentPosition(packs) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it("ignores persisted guided-intake when the URL has no path query", async () => {
    window.localStorage.setItem("archlucid_reviews_new_path_v2", "full-guided");
    window.localStorage.setItem("archlucid_reviews_new_full_guided_sub_v1", "guided-intake");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-job-chooser-section")).toBeInTheDocument();
    });

    expect(screen.queryByTestId("socratic-intake-wizard-stub")).toBeNull();
    expect(screen.queryByTestId("reviews-new-back-to-quick-start")).toBeNull();
  });

  it("clears orphan scopeGate when opening guided intake from the disclosure", async () => {
    seedReviewsNewSearchParams("scopeGate=1");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-more-path-guided-intake")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("reviews-new-more-path-guided-intake"));

    await waitFor(() => {
      expect(screen.getByTestId("socratic-intake-wizard-stub")).toBeTruthy();
    });

    expectNavigationCommitted("path=guided-intake");
    expect(pathSwitcherUrlHarness.committedHrefs.at(-1)?.includes("scopeGate=")).toBe(false);
  });

  it("clears stale detailed wizard query params when opening guided intake from the disclosure", async () => {
    seedReviewsNewSearchParams("step=4&mode=full&pilot=0&advancedConfig=1");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-more-path-guided-intake")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("reviews-new-more-path-guided-intake"));

    await waitFor(() => {
      expect(screen.getByTestId("socratic-intake-wizard-stub")).toBeTruthy();
    });

    expectNavigationCommitted("path=guided-intake");
    expect(pathSwitcherUrlHarness.committedHrefs.at(-1)?.includes("step=")).toBe(false);
    expect(pathSwitcherUrlHarness.committedHrefs.at(-1)?.includes("mode=")).toBe(false);
    expect(pathSwitcherUrlHarness.committedHrefs.at(-1)?.includes("pilot=")).toBe(false);
    expect(pathSwitcherUrlHarness.committedHrefs.at(-1)?.includes("advancedConfig=")).toBe(false);
  });

  it("clears orphan intakeStep when opening guided intake from the disclosure", async () => {
    seedReviewsNewSearchParams("intakeStep=2");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-more-path-guided-intake")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("reviews-new-more-path-guided-intake"));

    await waitFor(() => {
      expect(screen.getByTestId("socratic-intake-wizard-stub")).toBeTruthy();
    });

    expectNavigationCommitted("path=guided-intake");
    expect(pathSwitcherUrlHarness.committedHrefs.at(-1)?.includes("intakeStep=")).toBe(false);
  });

  it("opens guided intake from the disclosure without showing peer tabs", async () => {
    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-more-path-guided-intake")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("reviews-new-more-path-guided-intake"));

    await waitFor(() => {
      expect(screen.getByTestId("socratic-intake-wizard-stub")).toBeTruthy();
    });

    expect(screen.queryByTestId("reviews-new-path-toggle")).toBeNull();
    expect(screen.queryByTestId("reviews-new-job-chooser-section")).toBeNull();
    expect(screen.getByTestId("reviews-new-back-to-quick-start")).toBeInTheDocument();
    expectNavigationCommitted("path=guided-intake");
  });

  it("opens templates and imports from the disclosure and syncs path=detailed (TB-1867)", async () => {
    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-more-path-detailed")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("reviews-new-more-path-detailed"));

    await waitFor(() => {
      expect(screen.getByTestId("new-run-wizard-stub")).toBeTruthy();
    });

    expectNavigationCommitted("path=detailed");
  });

  it("clears orphan intakeStep when opening detailed wizard from the disclosure", async () => {
    seedReviewsNewSearchParams("intakeStep=2&scopeGate=1");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-more-path-detailed")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("reviews-new-more-path-detailed"));

    await waitFor(() => {
      expect(screen.getByTestId("new-run-wizard-stub")).toBeTruthy();
    });

    expectNavigationCommitted("path=detailed");
    expect(pathSwitcherUrlHarness.committedHrefs.at(-1)?.includes("intakeStep=")).toBe(false);
    expect(pathSwitcherUrlHarness.committedHrefs.at(-1)?.includes("scopeGate=")).toBe(false);
  });

  it("opens guided intake when path=guided-intake is in the query string", async () => {
    seedReviewsNewSearchParams("path=guided-intake");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("socratic-intake-wizard-stub")).toBeTruthy();
    });

    expect(screen.queryByTestId("reviews-new-path-toggle")).toBeNull();
    expect(screen.getByTestId("reviews-new-back-to-quick-start")).toBeInTheDocument();
  });

  it("clears intakeStep when returning to quick-review", async () => {
    seedReviewsNewSearchParams("path=guided-intake&intakeStep=2");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("socratic-intake-wizard-stub")).toBeTruthy();
    });

    fireEvent.click(screen.getByTestId("reviews-new-back-to-quick-start"));

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-job-chooser-section")).toBeInTheDocument();
    });

    expectNavigationCommitted("path=quick-review");
    expect(pathSwitcherUrlHarness.committedHrefs.at(-1)?.includes("intakeStep=")).toBe(false);
  });

  it("clears the legacy example alias when returning to quick-review", async () => {
    seedReviewsNewSearchParams("path=guided-intake&example=healthcare-claims-intake");
    window.history.replaceState(
      null,
      "",
      "/architecture/reviews/new?path=guided-intake&example=healthcare-claims-intake",
    );

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("socratic-intake-wizard-stub")).toBeTruthy();
    });

    fireEvent.click(screen.getByTestId("reviews-new-back-to-quick-start"));

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-job-chooser-section")).toBeInTheDocument();
    });

    expect(window.location.search).toBe("?path=quick-review");
  });

  it("clears stale detailed wizard query params when returning to quick-review", async () => {
    seedReviewsNewSearchParams("path=detailed&step=4&mode=full&pilot=0");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("new-run-wizard-stub")).toBeTruthy();
    });

    fireEvent.click(screen.getByTestId("reviews-new-back-to-quick-start"));

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-job-chooser-section")).toBeInTheDocument();
    });

    expectNavigationCommitted("path=quick-review");
    expect(pathSwitcherUrlHarness.committedHrefs.at(-1)?.includes("step=")).toBe(false);
    expect(pathSwitcherUrlHarness.committedHrefs.at(-1)?.includes("mode=")).toBe(false);
    expect(pathSwitcherUrlHarness.committedHrefs.at(-1)?.includes("pilot=")).toBe(false);
  });

  it("clears quick-start disclosure params when returning to quick-review", async () => {
    seedReviewsNewSearchParams(
      "path=detailed&simplifiedPilotAdvancedConfigOpen=1&firstPilotStandardsSelectionOpen=1&reviewsNewMoreWaysToStartOpen=1",
    );

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("new-run-wizard-stub")).toBeTruthy();
    });

    fireEvent.click(screen.getByTestId("reviews-new-back-to-quick-start"));

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-job-chooser-section")).toBeInTheDocument();
    });

    const lastHref = pathSwitcherUrlHarness.committedHrefs.at(-1) ?? "";

    expect(lastHref).toContain("path=quick-review");
    expect(lastHref.includes("simplifiedPilotAdvancedConfigOpen=")).toBe(false);
    expect(lastHref.includes("firstPilotStandardsSelectionOpen=")).toBe(false);
    expect(lastHref.includes("reviewsNewMoreWaysToStartOpen=")).toBe(false);
  });

  it("clears returning job chooser and guided view-all params when returning to quick-review", async () => {
    seedReviewsNewSearchParams(
      "path=detailed&reviewsNewReturningJobChooserOpen=1&guidedIntakeViewAllClarificationsOpen=1",
    );

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("new-run-wizard-stub")).toBeTruthy();
    });

    fireEvent.click(screen.getByTestId("reviews-new-back-to-quick-start"));

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-job-chooser-section")).toBeInTheDocument();
    });

    const lastHref = pathSwitcherUrlHarness.committedHrefs.at(-1) ?? "";

    expect(lastHref).toContain("path=quick-review");
    expect(lastHref.includes("reviewsNewReturningJobChooserOpen=")).toBe(false);
    expect(lastHref.includes("guidedIntakeViewAllClarificationsOpen=")).toBe(false);
  });

  it("clears full-wizard evidence source params when returning to quick-review", async () => {
    seedReviewsNewSearchParams("path=detailed&evidenceSource=azure-export&demoScenario=default");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("new-run-wizard-stub")).toBeTruthy();
    });

    fireEvent.click(screen.getByTestId("reviews-new-back-to-quick-start"));

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-job-chooser-section")).toBeInTheDocument();
    });

    const lastHref = pathSwitcherUrlHarness.committedHrefs.at(-1) ?? "";

    expect(lastHref).toContain("path=quick-review");
    expect(lastHref.includes("evidenceSource=")).toBe(false);
    expect(lastHref.includes("demoScenario=")).toBe(false);
  });

  it("returns to the job chooser when back to quick start clears accelerator deep-link params", async () => {
    seedReviewsNewSearchParams("baseline=1&accelerator=ai-llm-workload");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("new-run-wizard-stub")).toBeTruthy();
    });

    fireEvent.click(screen.getByTestId("reviews-new-back-to-quick-start"));

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-job-chooser-section")).toBeInTheDocument();
    });

    expectNavigationCommitted("path=quick-review");
  });

  it("asks the Next router to drop the accelerator query when returning to quick start", async () => {
    seedReviewsNewSearchParams("baseline=1&accelerator=ai-llm-workload");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("new-run-wizard-stub")).toBeTruthy();
    });

    replace.mockClear();
    fireEvent.click(screen.getByTestId("reviews-new-back-to-quick-start"));

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-job-chooser-section")).toBeInTheDocument();
    });

    const replacedHref = String(replace.mock.calls.at(-1)?.[0] ?? "");
    expect(replacedHref).toContain("path=quick-review");
    expect(replacedHref.includes("accelerator=")).toBe(false);
  });

  it("keeps default review path hints when an accelerator pack deep link is used", async () => {
    seedReviewsNewSearchParams("baseline=1&accelerator=ai-llm-workload");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("new-run-wizard-stub")).toBeTruthy();
    });

    expect(screen.queryByTestId("reviews-new-job-chooser-section")).toBeNull();
    expect(screen.getByTestId("reviews-new-path-hint")).toHaveTextContent(REVIEWS_NEW_PATH_HINTS.detailed);
  });

  it("opens the templates wizard for greenfield preset without showing the job chooser", async () => {
    seedReviewsNewSearchParams("preset=greenfield");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("new-run-wizard-stub")).toBeTruthy();
    });

    expect(screen.queryByTestId("reviews-new-job-chooser-section")).toBeNull();
  });

  it("skips the job chooser when a valid example template deep link is present", async () => {
    seedReviewsNewSearchParams("template=customer-intake-modernization");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("first-pilot-intake-wizard-stub")).toBeTruthy();
    });

    expect(screen.queryByTestId("reviews-new-job-chooser-section")).toBeNull();
  });
});

describe("ReviewsNewPathSwitcher (returning tenant)", () => {
  beforeEach(() => {
    window.localStorage.clear();
    pathSwitcherUrlHarness.reset();
    seedReviewsNewSearchParams("");
    replace.mockClear();
    useCorePilotCommitContextQuery.mockReturnValue({
      isPending: false,
      data: { hasCommittedManifest: true, firstCommittedRunId: "run-committed-1", latestRunId: "run-committed-1" },
    });
  });

  it("leads with quick start and tucks the job chooser in a disclosure (TB-2332)", async () => {
    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-own-evidence-start")).toBeInTheDocument();
    });

    expect(screen.getByTestId("reviews-new-returning-job-chooser")).toBeInTheDocument();
    expect(screen.queryByTestId("reviews-new-specimen-preview")).not.toBeInTheDocument();
    expect(screen.getByTestId("reviews-new-primary-path-layout")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-new-more-intake-options")).toBeInTheDocument();
    expect(screen.queryByTestId("reviews-new-path-toggle")).toBeNull();
    expect(screen.queryByTestId("reviews-new-path-hint")).toBeNull();
  });

  it("opens guided intake from the disclosure without showing peer tabs", async () => {
    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-more-path-guided-intake")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("reviews-new-more-path-guided-intake"));

    await waitFor(() => {
      expect(screen.getByTestId("socratic-intake-wizard-stub")).toBeTruthy();
    });

    expect(screen.queryByTestId("reviews-new-path-toggle")).toBeNull();
    expect(screen.queryByTestId("reviews-new-job-chooser-section")).toBeNull();
    expect(screen.getByTestId("reviews-new-back-to-quick-start")).toBeInTheDocument();
    expectNavigationCommitted("path=guided-intake");
  });

  it("opens templates and imports from the disclosure and syncs path=detailed (TB-1867 / TB-2332)", async () => {
    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-more-path-detailed")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("reviews-new-more-path-detailed"));

    await waitFor(() => {
      expect(screen.getByTestId("new-run-wizard-stub")).toBeTruthy();
    });

    expect(screen.queryByTestId("reviews-new-path-toggle")).toBeNull();
    expectNavigationCommitted("path=detailed");
  });

  it("preserves unrelated query keys when switching paths from the disclosure (TB-1867)", async () => {
    seedReviewsNewSearchParams("intent=create-architecture");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-more-path-guided-intake")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("reviews-new-more-path-guided-intake"));

    await waitFor(() => {
      expect(screen.getByTestId("socratic-intake-wizard-stub")).toBeTruthy();
    });

    expectNavigationCommitted("intent=create-architecture");
    expectNavigationCommitted("path=guided-intake");
  });

  it("opens templates wizard when path=detailed is in the query string (TB-1867)", async () => {
    seedReviewsNewSearchParams("path=detailed");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("new-run-wizard-stub")).toBeTruthy();
    });

    expect(screen.queryByTestId("reviews-new-path-toggle")).toBeNull();
    expect(screen.queryByTestId("reviews-new-job-chooser-section")).toBeNull();
  });

  it("defaults to the job chooser when localStorage remembers guided-intake but the URL has no path query", async () => {
    window.localStorage.setItem("archlucid_reviews_new_path_v2", "full-guided");
    window.localStorage.setItem("archlucid_reviews_new_full_guided_sub_v1", "guided-intake");

    render(<ReviewsNewPathSwitcher />);

    await waitFor(() => {
      expect(screen.getByTestId("reviews-new-job-chooser-section")).toBeInTheDocument();
    });

    expect(screen.queryByTestId("socratic-intake-wizard-stub")).toBeNull();
    expect(screen.queryByTestId("reviews-new-back-to-quick-start")).toBeNull();
  });
});
