import { Suspense } from "react";

import { EngineeringCoverageGapImpactsShellClient } from "./EngineeringCoverageGapImpactsShellClient";

export default function EngineeringCoverageGapImpactsPage() {
  return (
    <Suspense fallback={null}>
      <EngineeringCoverageGapImpactsShellClient />
    </Suspense>
  );
}