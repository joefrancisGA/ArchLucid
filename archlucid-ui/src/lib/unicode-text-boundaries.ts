const graphemes = typeof Intl.Segmenter === "function"
  ? new Intl.Segmenter(undefined, { granularity: "grapheme" })
  : undefined;

function splitsSurrogatePair(text: string, index: number): boolean {
  const head = text.charCodeAt(index - 1);
  const tail = text.charCodeAt(index);

  return head >= 0xd800 && head <= 0xdbff && tail >= 0xdc00 && tail <= 0xdfff;
}

/** UTF-16 budget for a wire field. Never cuts a well-formed code point in two. */
export function scalarPrefix(text: string, maxUnits: number): string {
  const end = Math.max(0, Math.min(text.length, maxUnits));
  return text.slice(0, splitsSurrogatePair(text, end) ? end - 1 : end);
}

/** UTF-16 display budget snapped back to the last complete visible character. */
export function graphemePrefix(text: string, maxUnits: number): string {
  const end = Math.max(0, Math.min(text.length, maxUnits));
  if (end === 0 || end === text.length) {
    return text.slice(0, end);
  }

  const segment = graphemes?.segment(text).containing(end);
  return segment ? text.slice(0, segment.index) : scalarPrefix(text, end);
}

/** First display boundary at or after the proposed start of a retained suffix. */
export function graphemeStartAtOrAfter(text: string, start: number): number {
  const index = Math.max(0, Math.min(text.length, start));
  const segment = graphemes?.segment(text).containing(index);
  if (segment) {
    return segment.index === index ? index : segment.index + segment.segment.length;
  }

  return splitsSurrogatePair(text, index) ? index + 1 : index;
}

export function graphemeSuffix(text: string, maxUnits: number): string {
  return text.slice(graphemeStartAtOrAfter(text, text.length - Math.max(0, maxUnits)));
}
