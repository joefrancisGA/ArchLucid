import {
  setUserFirstSessionPurpose,
  setUserWorkingCareerRehearsalDoor,
  setUserWorkspaceMode,
} from "@/lib/api/user-preferences";
import {
  bootstrapDedicatedWorkspaceScope,
  returnToDedicatedWorkspaceFromSample,
} from "@/lib/operator/operator-scope-bootstrap";
import { visitSampleWorkspaceScope } from "@/lib/operator/operator-scope-actions";

/** Leave Training: dedicated live scope, Working + Record defaults, explicit live purpose (ADR 0102 / LS-014). */
export async function exitLiveSeatTraining(): Promise<boolean> {
  const returnedFromSample = returnToDedicatedWorkspaceFromSample();

  if (!returnedFromSample) {
    const bootstrapped = await bootstrapDedicatedWorkspaceScope();

    if (!bootstrapped) {
      return false;
    }
  }

  try {
    await setUserFirstSessionPurpose("live");
    await setUserWorkspaceMode("working");
    await setUserWorkingCareerRehearsalDoor("career");

    return true;
  } catch {
    if (returnedFromSample) {
      visitSampleWorkspaceScope();
    }

    return false;
  }
}
