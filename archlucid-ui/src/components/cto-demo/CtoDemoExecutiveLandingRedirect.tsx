"use client";

import { useEffect } from "react";

import { CtoDemoSponsorLandingRedirectStatus } from "@/components/cto-demo/cto-demo-sponsor-landing-redirect-status";
import { getStartCtoDemoTourHref, readBuyerCtoDemoTourActive } from "@/lib/buyer/buyer-cto-demo-tour";
import { isCtoDemoSponsorLandingEnv } from "@/lib/cto-demo-presenter-pack";

/** Redirects packaged demo home to the sponsor report landing (#4). */
export function CtoDemoSponsorLandingRedirect() {
  const shouldRedirect = isCtoDemoSponsorLandingEnv() && readBuyerCtoDemoTourActive();

  useEffect(() => {
    if (!shouldRedirect) {
      return;
    }

    window.location.replace(getStartCtoDemoTourHref());
  }, [shouldRedirect]);

  if (!shouldRedirect) {
    return null;
  }

  return <CtoDemoSponsorLandingRedirectStatus />;
}
