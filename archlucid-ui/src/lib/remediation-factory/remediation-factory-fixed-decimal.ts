function remediationFactoryPlainDecimal(decimalText: string): string {
  if (!decimalText.includes("e")) {
    return decimalText;
  }

  const [coefficient, exponentText] = decimalText.split("e");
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

  // Carry one in the decimal text so rounding stays exact on the ES2017 target.
  const keptDigits = `${whole}${fraction}`;
  let carryIndex = keptDigits.length - 1;
  while (carryIndex >= 0 && keptDigits[carryIndex] === "9") {
    carryIndex -= 1;
  }
  const carriedZeros = "0".repeat(keptDigits.length - carryIndex - 1);
  const padded = carryIndex < 0
    ? `1${carriedZeros}`
    : `${keptDigits.slice(0, carryIndex)}${Number(keptDigits[carryIndex]) + 1}${carriedZeros}`;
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
  // Preserve the stored number before applying the single half-up rounding step.
  const plain = remediationFactoryPlainDecimal(Math.abs(value).toString());
  const rounded = remediationFactoryRoundPlainDecimalHalfUp(plain, digits);

  if (negative && !remediationFactoryFixedDecimalIsZero(rounded)) {
    return `-${rounded}`;
  }

  return rounded;
}
