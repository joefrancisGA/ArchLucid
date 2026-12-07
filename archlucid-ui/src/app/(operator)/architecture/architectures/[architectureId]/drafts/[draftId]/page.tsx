import { notFound, redirect } from "next/navigation";

import { ArchitectureNestedDraftPageClient } from "@/app/(operator)/architecture/architectures/[architectureId]/drafts/[draftId]/ArchitectureNestedDraftPageClient";
import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { getDraftRequest } from "@/lib/api/draft-intake-api";
import { architectureDraftSpawnedRunId } from "@/lib/architecture/architecture-draft-handoff-gate";
import { architectureIdentityPath } from "@/lib/architecture/architecture-routes";
import { resolveArchitectureRouteSegment } from "@/lib/architecture/resolve-architecture-route-segment";
import { isApiRequestError } from "@/lib/api-request-error";
import { getServerResolvedScopeHeaders } from "@/lib/server-operator-scope";
import { isInvalidGuidOrSlugRouteToken } from "@/lib/route-dynamic-param";
import { readServerWorkingModeFromBffSession } from "@/lib/workspace-mode/read-server-working-mode";

type NestedArchitectureDraftPageProps = {
  readonly params: Promise<{ architectureId: string; draftId: string }>;
};

function decodeRouteSegment(raw: string): string {
  const trimmed = raw.trim();

  try {
    return decodeURIComponent(trimmed);
  } catch {
    return "";
  }
}

/** Working nested architecture draft editor — spawn-locked architecture drafts hand off to the architecture desk (AO-05 / AO-07). */
export default async function NestedArchitectureDraftPage(
  props: NestedArchitectureDraftPageProps,
): Promise<React.JSX.Element> {
  const { architectureId: rawArchitectureId, draftId: rawDraftId } = await props.params;
  const architectureSegment = decodeRouteSegment(rawArchitectureId);
  const draftId = decodeRouteSegment(rawDraftId);

  if (isInvalidGuidOrSlugRouteToken(architectureSegment) || isInvalidGuidOrSlugRouteToken(draftId)) {
    notFound();
  }

  const resolved = await resolveArchitectureRouteSegment(architectureSegment);

  if (resolved.kind !== "identity") {
    notFound();
  }

  const architectureId = resolved.architectureId;
  const scopeHeaders = await getServerResolvedScopeHeaders();

  try {
    const draft = await getDraftRequest(draftId, { scopeHeaders });
    const parentArchitectureId = draft.architectureId?.trim() ?? "";

    if (parentArchitectureId.length > 0 && parentArchitectureId !== architectureId) {
      notFound();
    }

    const workingMode = await readServerWorkingModeFromBffSession();
    const spawnedRunId = architectureDraftSpawnedRunId(draft);

    if (workingMode && spawnedRunId !== null) {
      redirect(architectureIdentityPath(architectureId));
    }
  } catch (error: unknown) {
    if (isApiRequestError(error) && error.httpStatus === 404) {
      notFound();
    }

    throw error;
  }

  return (
    <OperatorPageContainer variant="workflow">
      <div className="mt-6 space-y-4">
        <ArchitectureNestedDraftPageClient architectureId={architectureId} draftId={draftId} />
      </div>
    </OperatorPageContainer>
  );
}