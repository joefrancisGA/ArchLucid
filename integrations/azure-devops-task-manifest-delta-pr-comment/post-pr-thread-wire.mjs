/**
 * Canonical JSON bodies for Azure DevOps Git PR threads + statuses (REST 7.1).
 * Must stay byte-identical to `AzureDevOpsPullRequestWireFormat` in C# (ADR 0024).
 */
export function buildThreadCreateJson(markdown) {
  return JSON.stringify({
    comments: [{ parentCommentId: 0, content: markdown ?? "", commentType: 1 }],
    status: 1,
  });
}

export function buildStatusCreateJson(description, targetUrl) {
  let desc = description ?? "";
  const maxDescriptionUnits = 512;
  if (desc.length > maxDescriptionUnits) {
    const high = desc.charCodeAt(maxDescriptionUnits - 1);
    const low = desc.charCodeAt(maxDescriptionUnits);
    const splitsPair = high >= 0xd800 && high <= 0xdbff && low >= 0xdc00 && low <= 0xdfff;
    desc = desc.slice(0, splitsPair ? maxDescriptionUnits - 1 : maxDescriptionUnits);
  }

  const o = {
    state: "succeeded",
    description: desc,
    context: { name: "archlucid-manifest", genre: "archlucid" },
  };

  const t = targetUrl && String(targetUrl).trim();
  if (t) o.targetUrl = t;

  return JSON.stringify(o);
}
