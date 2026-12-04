import { graphemePrefix } from "@/lib/unicode-text-boundaries";

/**
 * Preferred first sentence for buyer-polished Ask answers (Risk/Evidence/… layouts).
 *
 * Prefer ending on `.`, `!`, or `?`. Otherwise cap the lead and keep the remaining answer in the body.
 */
export function splitBuyerAskSponsorLead(text: string): { readonly sentence: string; readonly rest: string } {
  const t = text.trim();

  if (t.length === 0) {
    return { sentence: "", rest: "" };
  }

  const match = /^(.+?[.!?])([\s\S]*)$/u.exec(t);

  if (match !== null && match[1] !== undefined) {
    const sentence = match[1].trim();
    const rest = (match[2] ?? "").trim();

    return { sentence, rest };
  }

  const lead = graphemePrefix(t, 260);

  return { sentence: lead.trimEnd(), rest: t.slice(lead.length).trimStart() };
}
