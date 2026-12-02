export const POLICY_PACK_CLOUD_MISMATCH_MESSAGE =
  "Selected policy packs may not match the stated cloud target. Adjust packs or cloud target before starting.";

/** TB-2322: a provider-scoped pack cannot establish the governance bar for another cloud. */
export const CLOUD_TARGET_NOT_STORED_MESSAGE = "Cloud target was not stored." as const;

// Use the bundled provider ID shapes for new mismatch cases. A substring such
// as "aws" in a custom pack ID like "privacy-laws" is not enough to block intake.
const AWS_PACK_ID = /^(?:cis-)?aws(?:[-@]|$)/;
const GCP_PACK_ID = /^(?:cis-)?gcp(?:[-@]|$)/;

export function evaluatePolicyPackCloudMismatch(
  cloudProvider: string | null | undefined,
  policyReferences: readonly string[],
): string | null {
  const refs = policyReferences.map((ref) => ref.trim().toLowerCase()).filter((ref) => ref.length > 0);
  const mentionsAzurePack = refs.some((ref) => ref.includes("azure"));
  const mentionsAwsPack = refs.some((ref) => ref.includes("aws"));
  const mentionsGcpPack = refs.some((ref) => ref.includes("gcp") || ref.includes("google"));
  const mentionsCloudPack = mentionsAzurePack || mentionsAwsPack || mentionsGcpPack;

  if (cloudProvider == null) {
    return mentionsCloudPack ? CLOUD_TARGET_NOT_STORED_MESSAGE : null;
  }

  const cloud = cloudProvider.trim().toLowerCase();
  if (cloud === "none") {
    return mentionsCloudPack ? "Cloud-specific policy packs are selected while the architecture is cloud-neutral." : null;
  }

  if (cloud !== "azure" && cloud !== "aws" && cloud !== "gcp") {
    return null;
  }

  const target = {
    azure: { label: "Azure", hasMatchingPack: mentionsAzurePack },
    aws: { label: "AWS", hasMatchingPack: mentionsAwsPack },
    gcp: { label: "Google Cloud", hasMatchingPack: mentionsGcpPack },
  }[cloud];

  if (target.hasMatchingPack) {
    return null;
  }

  // Preserve the existing Azure diagnostic when no matching pack was selected.
  const mismatched = [
    { label: "Azure", matches: mentionsAzurePack },
    { label: "AWS", matches: refs.some((ref) => AWS_PACK_ID.test(ref)) },
    { label: "Google Cloud", matches: refs.some((ref) => GCP_PACK_ID.test(ref)) },
  ].find((provider) => provider.matches);

  return mismatched === undefined
    ? null
    : `${mismatched.label}-focused policy packs are selected while the cloud target is ${target.label}.`;
}
