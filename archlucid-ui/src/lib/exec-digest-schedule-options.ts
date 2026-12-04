import { DEFAULT_IANA_TIME_ZONE_ID } from "@/lib/default-iana-time-zone";
import { formatIanaTimeZoneOptionLabel } from "@/lib/iana-time-zone-select";

import type { ExecDigestScheduleFormState } from "./exec-digest-schedule-form-state";
import { formatExecDigestSendTimeLabel } from "./exec-digest-schedule-validation";

export const EXEC_DIGEST_DAY_NAMES: readonly string[] = [
  "Sunday",
  "Monday",
  "Tuesday",
  "Wednesday",
  "Thursday",
  "Friday",
  "Saturday",
];

export const EXEC_DIGEST_HOUR_OPTIONS: readonly { readonly value: number; readonly label: string }[] = Array.from(
  { length: 24 },
  (_, hour) => ({
    value: hour,
    label: formatExecDigestSendTimeLabel(hour),
  }),
);

/** Human-readable cadence label for sponsor digest sends. */
export function formatExecDigestCadenceLabel(form: ExecDigestScheduleFormState): string {
  const dayName: string = EXEC_DIGEST_DAY_NAMES[form.dayOfWeek] ?? "Not returned";
  const timeLabel: string = formatExecDigestSendTimeLabel(form.hourOfDay);

  return `${dayName} at ${timeLabel}`;
}

/** Customer sentence for the configured cadence (independent of active/paused). */
export function formatExecDigestConfiguredCadenceSentence(form: ExecDigestScheduleFormState): string {
  const dayName: string = EXEC_DIGEST_DAY_NAMES[form.dayOfWeek] ?? "Not returned";
  const timeLabel: string = formatExecDigestSendTimeLabel(form.hourOfDay);
  const zoneLabel: string = formatIanaTimeZoneOptionLabel(form.ianaTimeZoneId);

  return `Every ${dayName} at ${timeLabel} ${zoneLabel}`;
}

export function formatExecDigestLiveScheduleSummary(
  form: ExecDigestScheduleFormState,
  isConfigured: boolean,
): string {
  const configured = formatExecDigestConfiguredCadenceSentence(form);

  if (!form.emailEnabled) {
    if (!isConfigured) {
      return configured;
    }

    return `Configured for ${configured.charAt(0).toLowerCase()}${configured.slice(1)}. Delivery is currently paused.`;
  }

  return configured;
}

type ZonedDateTimeParts = {
  readonly year: number;
  readonly month: number;
  readonly day: number;
  readonly hour: number;
  readonly minute: number;
  readonly second: number;
};

function getZonedDateTimeParts(instant: Date, formatter: Intl.DateTimeFormat): ZonedDateTimeParts {
  const parts = Object.fromEntries(formatter.formatToParts(instant).map((part) => [part.type, part.value]));

  return {
    year: Number(parts.year),
    month: Number(parts.month),
    day: Number(parts.day),
    hour: Number(parts.hour),
    minute: Number(parts.minute),
    second: Number(parts.second),
  };
}

const DAY_MS = 24 * 60 * 60 * 1000;

function zonedWallHourStart(
  year: number,
  month: number,
  day: number,
  hour: number,
  formatter: Intl.DateTimeFormat,
): Date | null {
  const nominalUtc = Date.UTC(year, month - 1, day, hour);
  let earliest: Date | null = null;

  // Try offsets on both sides of a clock change. Round-tripping rejects a skipped hour,
  // keeps a partially skipped hour (for example 02:30), and picks the first repeated hour.
  for (const probeUtc of [nominalUtc - DAY_MS, nominalUtc, nominalUtc + DAY_MS]) {
    const probe = getZonedDateTimeParts(new Date(probeUtc), formatter);
    const offset = Date.UTC(probe.year, probe.month - 1, probe.day, probe.hour, probe.minute, probe.second) - probeUtc;
    const candidate = new Date(nominalUtc - offset);
    const local = getZonedDateTimeParts(candidate, formatter);

    if (
      local.year === year && local.month === month && local.day === day && local.hour === hour
      && (earliest === null || candidate.getTime() < earliest.getTime())
    ) {
      earliest = candidate;
    }
  }

  return earliest;
}

/** Next configured local send hour, skipping a week when that wall-clock hour does not exist. */
export function computeExecDigestNextSendInstant(
  form: Pick<ExecDigestScheduleFormState, "dayOfWeek" | "hourOfDay" | "ianaTimeZoneId">,
  from: Date = new Date(),
): Date | null {
  const timeZoneId = form.ianaTimeZoneId.trim() || DEFAULT_IANA_TIME_ZONE_ID;
  const formatter = new Intl.DateTimeFormat("en-US", {
    timeZone: timeZoneId,
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit",
    hourCycle: "h23",
  });
  const fromParts = getZonedDateTimeParts(from, formatter);

  // UTC fields are only a calendar-numbering device here, not instants in the target zone.
  for (let offset = 0; offset <= 14; offset += 1) {
    const localDate = new Date(Date.UTC(fromParts.year, fromParts.month - 1, fromParts.day + offset));

    if (localDate.getUTCDay() !== form.dayOfWeek) {
      continue;
    }

    const candidate = zonedWallHourStart(
      localDate.getUTCFullYear(),
      localDate.getUTCMonth() + 1,
      localDate.getUTCDate(),
      form.hourOfDay,
      formatter,
    );

    if (candidate !== null && candidate.getTime() > from.getTime()) {
      return candidate;
    }
  }

  return null;
}

export function formatExecDigestNextOccurrenceLabel(instant: Date, timeZoneId: string): string {
  const formatter = new Intl.DateTimeFormat("en-US", {
    timeZone: timeZoneId,
    weekday: "long",
    month: "long",
    day: "numeric",
    hour: "numeric",
    minute: "2-digit",
    timeZoneName: "short",
  });
  const parts = formatter.formatToParts(instant);
  const lookup = (type: Intl.DateTimeFormatPartTypes): string =>
    parts.find((part) => part.type === type)?.value ?? "";

  return `${lookup("weekday")}, ${lookup("month")} ${lookup("day")} at ${lookup("hour")}:${lookup("minute")} ${lookup("dayPeriod")} ${lookup("timeZoneName")}`
    .replace(/\s+/g, " ")
    .trim();
}

/** Human-readable next-send line for saved schedule summaries. */
export function formatExecDigestNextSendPreview(
  form: ExecDigestScheduleFormState,
  isConfigured: boolean,
): string {
  if (!form.emailEnabled) {
    if (!isConfigured) {
      return "Not scheduled until delivery is enabled";
    }

    return "Not scheduled while delivery is paused";
  }

  const next = computeExecDigestNextSendInstant(form);

  if (next !== null) {
    return formatExecDigestNextOccurrenceLabel(next, form.ianaTimeZoneId);
  }

  const zoneLabel: string = formatIanaTimeZoneOptionLabel(form.ianaTimeZoneId);

  return `${formatExecDigestCadenceLabel(form)} (${zoneLabel})`;
}

export function resolveBrowserTimeZoneIdForExecDigest(): string {
  return DEFAULT_IANA_TIME_ZONE_ID;
}
