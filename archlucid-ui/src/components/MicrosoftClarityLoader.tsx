"use client";

import { useEffect } from "react";

import { MARKETING_ANALYTICS_CONSENT_STORAGE_KEY } from "@/lib/marketing-analytics-consent";

/**
 * Loads Microsoft Clarity after explicit consent. CSP must allow https://www.clarity.ms (next.config.ts).
 */
export function MicrosoftClarityLoader(props: { projectId: string }) {
  useEffect(() => {
    if (props.projectId.length === 0)
      return;

    const tryLoad = (): void => {
      if (typeof window === "undefined")
        return;

      let consent: string | null = null;

      try {
        consent = window.localStorage.getItem(MARKETING_ANALYTICS_CONSENT_STORAGE_KEY);
      } catch {
        return;
      }

      if (consent !== "granted")
        return;

      const w = window as Window & { clarity?: (action: string, id: string) => void };

      if (w.clarity)
        return;

      const scriptSrc = `https://www.clarity.ms/tag/${encodeURIComponent(props.projectId)}`;
      if (Array.from(document.scripts).some((script) => script.src === scriptSrc))
        return;

      const script = document.createElement("script");
      script.async = true;
      script.src = scriptSrc;
      document.head.append(script);
    };

    tryLoad();

    const onConsentChanged = (): void => tryLoad();

    window.addEventListener("archlucid-marketing-consent-changed", onConsentChanged);

    return () => window.removeEventListener("archlucid-marketing-consent-changed", onConsentChanged);
  }, [props.projectId]);

  return null;
}
