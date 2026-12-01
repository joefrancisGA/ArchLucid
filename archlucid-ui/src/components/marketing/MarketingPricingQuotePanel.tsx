"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { useEffect, useRef, useState } from "react";

import { Button } from "@/components/ui/button";
import {
  CUSTOM_POLICY_PACK_TIER_INTEREST_LABEL,
} from "@/lib/marketing-custom-policy-pack-authoring";
import { PRICING_AL_EVAL_ACCEPTANCE_LINE } from "@/lib/marketing/pricing-al-eval-acceptance-copy";
import {
  PROCUREMENT_AL_EVAL_ANCHOR_FRAGMENT,
  PROCUREMENT_AL_EVAL_ANCHOR_TEST_ID,
} from "@/lib/procurement/procurement-evidence-map-anchors";

const QUOTE_REQUEST_SECTION_ID = "pricing-quote-request";
const MAX_MESSAGE_CHARS = 2000;
const QUOTE_REQUEST_ERROR_MESSAGE = "We couldn't submit your request. Please try again.";

function buildQuoteMessageBody(
  userMessage: string,
  industry: string,
  procurementTimeline: string,
  deploymentPreference: string,
  dataSensitivity: string,
  expectedMonthlyReviewVolume: string,
): string {
  const lines: string[] = [];

  if (industry.trim().length > 0) {
    lines.push(`Industry: ${industry.trim()}`);
  }

  if (procurementTimeline.trim().length > 0) {
    lines.push(`Procurement timeline: ${procurementTimeline.trim()}`);
  }

  if (deploymentPreference.trim().length > 0) {
    lines.push(`Deployment preference: ${deploymentPreference.trim()}`);
  }

  if (dataSensitivity.trim().length > 0) {
    lines.push(`Data sensitivity: ${dataSensitivity.trim()}`);
  }

  if (expectedMonthlyReviewVolume.trim().length > 0) {
    lines.push(`Expected monthly review volume: ${expectedMonthlyReviewVolume.trim()}`);
  }

  if (lines.length > 0) {
    lines.push("");
  }

  lines.push(userMessage.trim());

  return lines.join("\n");
}

/** Anonymous quote request — POST `/v1/marketing/pricing/quote-request` via same-origin proxy. */
export type MarketingPricingQuotePanelProps = {
  initialTierInterest?: string;
  openOnMount?: boolean;
};

export function MarketingPricingQuotePanel(props: MarketingPricingQuotePanelProps = {}) {
  const initialTierInterest = props.initialTierInterest ?? "Professional";
  const openOnMount = props.openOnMount ?? false;
  const [workEmail, setWorkEmail] = useState("");
  const [companyName, setCompanyName] = useState("");
  const [tierInterest, setTierInterest] = useState(initialTierInterest);
  const [industry, setIndustry] = useState("");
  const [procurementTimeline, setProcurementTimeline] = useState("");
  const [deploymentPreference, setDeploymentPreference] = useState("");
  const [dataSensitivity, setDataSensitivity] = useState("");
  const [expectedMonthlyReviewVolume, setExpectedMonthlyReviewVolume] = useState("");
  const [message, setMessage] = useState("");
  const [websiteUrl, setWebsiteUrl] = useState("");
  const [busy, setBusy] = useState(false);
  const [done, setDone] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [panelOpen, setPanelOpen] = useState(false);
  const quoteInFlightRef = useRef(false);

  useEffect(() => {
    if (typeof window === "undefined") {
      return;
    }

    const quoteHash = `#${QUOTE_REQUEST_SECTION_ID}`;
    const openForQuoteHash = () => {
      if (window.location.hash === quoteHash) {
        setPanelOpen(true);
      }
    };

    // The public header's link can drop campaign query params without firing hashchange.
    const openForSamePageQuoteLink = (event: MouseEvent) => {
      if (event.button !== 0 || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) {
        return;
      }

      const link = event.target instanceof Element ? event.target.closest<HTMLAnchorElement>("a[href]") : null;
      if (
        link?.hash === quoteHash &&
        link.origin === window.location.origin &&
        link.pathname === window.location.pathname &&
        (!link.target || link.target === "_self") &&
        !link.hasAttribute("download")
      ) {
        setPanelOpen(true);
      }
    };

    if (openOnMount) {
      setPanelOpen(true);
    } else {
      openForQuoteHash();
    }

    window.addEventListener("hashchange", openForQuoteHash);
    document.addEventListener("click", openForSamePageQuoteLink);
    return () => {
      window.removeEventListener("hashchange", openForQuoteHash);
      document.removeEventListener("click", openForSamePageQuoteLink);
    };
  }, [openOnMount]);

  useEffect(() => {
    setTierInterest(initialTierInterest);
  }, [initialTierInterest]);

  async function onSubmit(e: React.FormEvent): Promise<void> {
    e.preventDefault();

    if (quoteInFlightRef.current) {
      return;
    }

    const normalizedWorkEmail = workEmail.trim();
    const normalizedCompanyName = companyName.trim();

    if (normalizedWorkEmail.length === 0 || normalizedCompanyName.length === 0) {
      setError("Work email and company are required.");
      return;
    }

    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(normalizedWorkEmail)) {
      setError("Enter a valid work email.");
      return;
    }

    const composed = buildQuoteMessageBody(
      message,
      industry,
      procurementTimeline,
      deploymentPreference,
      dataSensitivity,
      expectedMonthlyReviewVolume,
    );

    if (composed.length > MAX_MESSAGE_CHARS) {
      setError(`Message and optional fields combined must be at most ${MAX_MESSAGE_CHARS} characters.`);

      return;
    }

    quoteInFlightRef.current = true;
    setBusy(true);
    setError(null);

    try {
      const res = await fetch("/api/proxy/v1/marketing/pricing/quote-request", {
        method: "POST",
        headers: { "Content-Type": "application/json", Accept: "application/json" },
        body: JSON.stringify({
          workEmail: normalizedWorkEmail,
          companyName: normalizedCompanyName,
          tierInterest,
          message: composed,
          websiteUrl,
        }),
      });

      if (!res.ok) {
        throw new Error(QUOTE_REQUEST_ERROR_MESSAGE);
      }

      setDone(true);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : "Request failed.");
    } finally {
      quoteInFlightRef.current = false;
      setBusy(false);
    }
  }

  return (
    <section
      data-testid="pricing-quote-request-section"
      id={QUOTE_REQUEST_SECTION_ID}
      aria-labelledby="quote-request-heading"
      className="mb-10 rounded-xl border border-neutral-200 bg-neutral-50 p-6 shadow-sm dark:border-neutral-800 dark:bg-neutral-900/60"
    >
      <h2 id="quote-request-heading" className={cn("mb-2 font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}>
        Request a quote
      </h2>
      <p className={cn("mb-4 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)}>
        Submit your procurement details and our sales team will follow up within one business day (UTC weekdays) with
        next steps — most teams consolidate requirements over email before workspace provisioning begins.
      </p>
      <p
        id={PROCUREMENT_AL_EVAL_ANCHOR_FRAGMENT}
        data-testid={PROCUREMENT_AL_EVAL_ANCHOR_TEST_ID}
        className={cn("mb-4 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}
      >
        {PRICING_AL_EVAL_ACCEPTANCE_LINE}
      </p>
      {done ? (
        <p
          className={cn("text-al-text-secondary dark:text-neutral-200", OPERATOR_TYPOGRAPHY.body)}
          role="status"
          data-testid="pricing-quote-request-confirmation"
        >
          Thanks — your request was received. A member of our team will reach out within one business day.
        </p>
      ) : !panelOpen ? (
        <div className="space-y-3">
          <p className={cn("m-0 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)}>
            Share work email, company, tier interest, and optional deployment context. We respond with procurement next steps.
          </p>
          <Button type="button" variant="primary" onClick={() => setPanelOpen(true)}>
            Request quote
          </Button>
        </div>
      ) : (
        <form className="space-y-4" onSubmit={(ev) => void onSubmit(ev)} noValidate>
          <div className="hidden" aria-hidden="true">
            <label htmlFor="pricing-quote-website">Website</label>
            <input
              id="pricing-quote-website"
              name="websiteUrl"
              tabIndex={-1}
              autoComplete="off"
              value={websiteUrl}
              onChange={(ev) => setWebsiteUrl(ev.target.value)}
              className={cn("w-full rounded border px-2 py-1", OPERATOR_TYPOGRAPHY.body)}
            />
          </div>
          <div className="grid gap-3 md:grid-cols-2">
            <label className={cn("flex flex-col gap-1", OPERATOR_TYPOGRAPHY.body)}>
              <span>Work email</span>
              <input
                required
                type="email"
                autoComplete="email"
                value={workEmail}
                onChange={(ev) => setWorkEmail(ev.target.value)}
                className="rounded border border-neutral-300 bg-white px-2 py-1 dark:border-neutral-700 dark:bg-neutral-950"
              />
            </label>
            <label className={cn("flex flex-col gap-1", OPERATOR_TYPOGRAPHY.body)}>
              <span>Company</span>
              <input
                required
                type="text"
                autoComplete="organization"
                value={companyName}
                onChange={(ev) => setCompanyName(ev.target.value)}
                className="rounded border border-neutral-300 bg-white px-2 py-1 dark:border-neutral-700 dark:bg-neutral-950"
              />
            </label>
            <label className={cn("flex flex-col gap-1 md:col-span-2", OPERATOR_TYPOGRAPHY.body)}>
              <span>Tier interest</span>
              <select
                value={tierInterest}
                onChange={(ev) => setTierInterest(ev.target.value)}
                className="rounded border border-neutral-300 bg-white px-2 py-1 dark:border-neutral-700 dark:bg-neutral-950"
              >
                <option>Team</option>
                <option>Professional</option>
                <option>Enterprise</option>
                <option value={CUSTOM_POLICY_PACK_TIER_INTEREST_LABEL}>
                  {CUSTOM_POLICY_PACK_TIER_INTEREST_LABEL}
                </option>
              </select>
            </label>
          </div>

          <details className="rounded-md border border-neutral-200 bg-neutral-50/80 p-3 dark:border-neutral-800 dark:bg-neutral-950/40">
            <summary className={cn("cursor-pointer select-none font-medium text-neutral-800 dark:text-neutral-200", OPERATOR_TYPOGRAPHY.body)}>
              Add deployment details (optional)
            </summary>
            <div className="mt-3 grid gap-3 md:grid-cols-2">
              <label className={cn("flex flex-col gap-1", OPERATOR_TYPOGRAPHY.body)}>
                <span>Industry</span>
                <input
                  type="text"
                  autoComplete="off"
                  value={industry}
                  onChange={(ev) => setIndustry(ev.target.value)}
                  className="rounded border border-neutral-300 bg-white px-2 py-1 dark:border-neutral-700 dark:bg-neutral-950"
                />
              </label>
              <label className={cn("flex flex-col gap-1", OPERATOR_TYPOGRAPHY.body)}>
                <span>Procurement timeline</span>
                <input
                  type="text"
                  value={procurementTimeline}
                  onChange={(ev) => setProcurementTimeline(ev.target.value)}
                  placeholder="e.g. Q3 RFP, 90-day pilot"
                  className="rounded border border-neutral-300 bg-white px-2 py-1 dark:border-neutral-700 dark:bg-neutral-950"
                />
              </label>
              <label className={cn("flex flex-col gap-1", OPERATOR_TYPOGRAPHY.body)}>
                <span>Deployment preference</span>
                <input
                  type="text"
                  autoComplete="off"
                  value={deploymentPreference}
                  onChange={(ev) => setDeploymentPreference(ev.target.value)}
                  placeholder="e.g. SaaS, customer-managed, single-tenant hosted"
                  className="rounded border border-neutral-300 bg-white px-2 py-1 dark:border-neutral-700 dark:bg-neutral-950"
                />
              </label>
              <label className={cn("flex flex-col gap-1", OPERATOR_TYPOGRAPHY.body)}>
                <span>Data sensitivity</span>
                <input
                  type="text"
                  autoComplete="off"
                  value={dataSensitivity}
                  onChange={(ev) => setDataSensitivity(ev.target.value)}
                  placeholder="e.g. PHI, regulated financial, no regulated data in scope"
                  className="rounded border border-neutral-300 bg-white px-2 py-1 dark:border-neutral-700 dark:bg-neutral-950"
                />
              </label>
              <label className={cn("flex flex-col gap-1 md:col-span-2", OPERATOR_TYPOGRAPHY.body)}>
                <span>Expected monthly review volume</span>
                <input
                  type="text"
                  autoComplete="off"
                  value={expectedMonthlyReviewVolume}
                  onChange={(ev) => setExpectedMonthlyReviewVolume(ev.target.value)}
                  placeholder="e.g. 2–5 architecture reviews per month"
                  className="rounded border border-neutral-300 bg-white px-2 py-1 dark:border-neutral-700 dark:bg-neutral-950"
                />
              </label>
            </div>
          </details>

          <label className={cn("flex flex-col gap-1", OPERATOR_TYPOGRAPHY.body)}>
            <span>Message</span>
            <span
              id="pricing-quote-message-help"
              className={cn("font-normal text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}
            >
              Add context not covered above; procurement and account teams follow up on details.
            </span>
            <textarea
              required
              maxLength={MAX_MESSAGE_CHARS}
              rows={4}
              value={message}
              onChange={(ev) => setMessage(ev.target.value)}
              aria-label="Message"
              aria-describedby="pricing-quote-message-help"
              className="rounded border border-neutral-300 bg-white px-2 py-1 dark:border-neutral-700 dark:bg-neutral-950"
            />
          </label>
          {error ? (
            <p className={cn("text-red-600", OPERATOR_TYPOGRAPHY.body)} role="alert">
              {error}
            </p>
          ) : null}
          <Button type="submit" disabled={busy}>
            {busy ? "Sending…" : "Submit quote request"}
          </Button>
        </form>
      )}
    </section>
  );
}
