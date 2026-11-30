import type { Metadata } from "next";
import { notFound } from "next/navigation";

import { resolveProductLineIdForServer } from "@/lib/product-line/resolve-product-line-id-server";

import { PublicIpAssessmentClient } from "./PublicIpAssessmentClient";

export const metadata: Metadata = {
  title: "Public IP assessment",
  robots: { index: false, follow: false },
};

// Read the non-public rollout setting at request time, even when it is unset.
export const dynamic = "force-dynamic";

export default async function PublicIpAssessmentPage({
  searchParams,
}: {
  readonly searchParams: Promise<{ snapshotId?: string | string[] }>;
}) {
  if (
    process.env.SECURENOW_FREE_PUBLIC_IP_ASSESSMENT_UI_ENABLED !== "true" ||
    (await resolveProductLineIdForServer()) !== "security"
  ) {
    notFound();
  }

  const { snapshotId } = await searchParams;

  return (
    <PublicIpAssessmentClient
      initialSnapshotId={typeof snapshotId === "string" ? snapshotId : ""}
      diagramEnabled={process.env.SECURENOW_FREE_ARCHITECTURE_DIAGRAM_UI_ENABLED === "true"}
    />
  );
}
