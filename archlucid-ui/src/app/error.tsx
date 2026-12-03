"use client";

import { RouteErrorFallback, type RouteErrorFallbackProps } from "@/components/RouteErrorFallback";

/** Handles errors below the root layout without pulling in operator workspace hooks. */
export default function AppError(props: RouteErrorFallbackProps) {
  return <RouteErrorFallback {...props} />;
}
