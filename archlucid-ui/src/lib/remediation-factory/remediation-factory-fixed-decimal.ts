function remediationFactoryPlainDecimal(precisionText: string): string {
  if (!precisionText.includes("e")) {
    return precisionText;
  }

  const [coefficient, exponentText] = precisionText.split("e");
  const exponent = Number(exponentText);
  const unsigned = coefficient.replace("-", "");
  const [whole, fraction = ""] = unsigned.split(".");
  const digits = `${whole}${fraction}`.replace(/^0+/, "") || "0";
  const point = whole.replace(/^0+/, "").length + exponent;

  if (point <= 0) {
    return `0.${"0".repeat(-point)}${digits}`;
  }

  if (point >= digits.length) {
    return `${digits}${"0".repeat(point - digits.length)}`;
  }

  return `${digits.slice(0, point)}.${digits.slice(point)}`;
}

function remediationFactoryJoinFixedDecimal(whole: string, fraction: string, digits: number): string {
  if (digits === 0) {
    return whole;
  }

  return `${whole}.${fraction}`;
}

function remediationFactoryRoundPlainDecimalHalfUp(plain: string, digits: number): string {
  const [wholeRaw, fractionRaw = ""] = plain.split(".");
  let whole = wholeRaw.replace(/^0+(?=\d)/, "") || "0";
  let fraction = fractionRaw.slice(0, digits).padEnd(digits, "0");
  const nextDigit = fractionRaw[digits] ?? "0";

  if (nextDigit < "5") {
    return remediationFactoryJoinFixedDecimal(whole, fraction, digits);
  }

  const incremented = String(BigInt(`${whole}${fraction}`) + 1n);
  const padded = incremented.padStart(whole.length + digits, "0");
  whole = padded.slice(0, padded.length - digits) || "0";
  fraction = digits === 0 ? "" : padded.slice(-digits);

  return remediationFactoryJoinFixedDecimal(whole, fraction, digits);
}

function remediationFactoryFixedDecimalIsZero(text: string): boolean {
  return /^0(?:\.0+)?$/.test(text);
}

/** Half-up decimal for metric tiles. Number.toFixed(2) renders 1.005 as 1.00. */
export function formatRemediationFactoryFixedDecimal(value: number, digits: number): string {
  const negative = value < 0;
  const plain = remediationFactoryPlainDecimal(Math.abs(value).toPrecision(12));
  const rounded = remediationFactoryRoundPlainDecimalHalfUp(plain, digits);

  if (negative && !remediationFactoryFixedDecimalIsZero(rounded)) {
    return `-${rounded}`;
  }

  return rounded;
}
