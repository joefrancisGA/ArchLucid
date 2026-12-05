"use client";

import { createDeferredComponentFromManifest } from "@/lib/operator/load-deferred-chunk-from-manifest";

// Keep the root route from eagerly creating the dashboard's other deferred wrappers.
export const CtoDemoSponsorLandingRedirectDeferred = createDeferredComponentFromManifest(
  "operator-home-cto-demo-sponsor-landing",
  { suppressLoading: true },
);
