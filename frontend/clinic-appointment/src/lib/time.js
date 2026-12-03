import { CLINIC_TIMEZONE } from "./config";

const DATE_ONLY_REGEX = /^\d{4}-\d{2}-\d{2}$/;
const HAS_TZ_REGEX = /(Z|[+-]\d{2}:?\d{2})$/i;

export function parseUtc(str) {
  if (!str) return null;
  if (str instanceof Date) {
    return Number.isNaN(str.getTime()) ? null : str;
  }

  const trimmed = String(str).trim();
  if (!trimmed) return null;

  const normalized = DATE_ONLY_REGEX.test(trimmed)
    ? `${trimmed}T00:00:00Z`
    : HAS_TZ_REGEX.test(trimmed)
      ? trimmed
      : `${trimmed}Z`;

  const date = new Date(normalized);
  return Number.isNaN(date.getTime()) ? null : date;
}

export function formatTime(utcStr) {
  const date = parseUtc(utcStr);
  if (!date) return "";

  return new Intl.DateTimeFormat("en-US", {
    timeZone: CLINIC_TIMEZONE,
    hour: "numeric",
    minute: "2-digit",
    hour12: true,
  }).format(date);
}

export function formatDate(utcStr) {
  if (!utcStr) return "";

  let date;
  if (typeof utcStr === "string" && DATE_ONLY_REGEX.test(utcStr.trim())) {
    date = new Date(`${utcStr.trim()}T12:00:00Z`);
  } else {
    date = parseUtc(utcStr);
  }

  if (!date || Number.isNaN(date.getTime())) return "";

  return new Intl.DateTimeFormat("en-US", {
    timeZone: CLINIC_TIMEZONE,
    year: "numeric",
    month: "short",
    day: "numeric",
  }).format(date);
}

export function formatDateTime(utcStr) {
  const date = parseUtc(utcStr);
  if (!date) return "";

  return new Intl.DateTimeFormat("en-US", {
    timeZone: CLINIC_TIMEZONE,
    year: "numeric",
    month: "short",
    day: "numeric",
    hour: "numeric",
    minute: "2-digit",
    hour12: true,
  }).format(date);
}

export function todayInClinic() {
  const parts = new Intl.DateTimeFormat("en-US", {
    timeZone: CLINIC_TIMEZONE,
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).formatToParts(new Date());

  const year = parts.find((p) => p.type === "year")?.value;
  const month = parts.find((p) => p.type === "month")?.value;
  const day = parts.find((p) => p.type === "day")?.value;

  return `${year}-${month}-${day}`;
}

export function addDays(isoDate, n) {
  const [year, month, day] = isoDate.split("-").map(Number);
  const utcDate = new Date(Date.UTC(year, month - 1, day + n));

  const y = utcDate.getUTCFullYear();
  const m = String(utcDate.getUTCMonth() + 1).padStart(2, "0");
  const d = String(utcDate.getUTCDate()).padStart(2, "0");
  return `${y}-${m}-${d}`;
}

function getClinicOffsetMs(utcDate) {
  const parts = new Intl.DateTimeFormat("en-US", {
    timeZone: CLINIC_TIMEZONE,
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit",
    hourCycle: "h23",
  }).formatToParts(utcDate);

  const get = (type) => Number(parts.find((p) => p.type === type)?.value || 0);
  const localAsUtc = Date.UTC(
    get("year"),
    get("month") - 1,
    get("day"),
    get("hour"),
    get("minute"),
    get("second")
  );

  const utcRounded = Math.floor(utcDate.getTime() / 1000) * 1000;
  return localAsUtc - utcRounded;
}

export function clinicDayRangeUtc(isoDate) {
  const [year, month, day] = isoDate.split("-").map(Number);
  const midnightAsUtc = new Date(Date.UTC(year, month - 1, day, 0, 0, 0, 0));
  const offsetMs = getClinicOffsetMs(midnightAsUtc);

  const startMs = midnightAsUtc.getTime() - offsetMs;
  const nextMidnightAsUtc = new Date(Date.UTC(year, month - 1, day + 1, 0, 0, 0, 0));
  const nextOffsetMs = getClinicOffsetMs(nextMidnightAsUtc);
  const endMs = nextMidnightAsUtc.getTime() - nextOffsetMs - 1;

  return {
    fromUtc: new Date(startMs).toISOString(),
    toUtc: new Date(endMs).toISOString(),
  };
}

export function mondayOfWeek(isoDate) {
  const [year, month, day] = isoDate.split("-").map(Number);
  const d = new Date(Date.UTC(year, month - 1, day));
  const dow = d.getUTCDay();
  const diffToMonday = dow === 0 ? -6 : 1 - dow;
  return addDays(isoDate, diffToMonday);
}

export function formatTimeOnly(timeStr) {
  if (!timeStr) return "";
  const [hStr = "0", mStr = "0"] = String(timeStr).split(":");
  const h = Number(hStr);
  const m = Number(mStr);
  if (Number.isNaN(h) || Number.isNaN(m)) return String(timeStr);
  const period = h >= 12 ? "PM" : "AM";
  const hour12 = h % 12 === 0 ? 12 : h % 12;
  return `${hour12}:${String(m).padStart(2, "0")} ${period}`;
}

export function ensureTimeSeconds(timeStr) {
  const trimmed = String(timeStr || "").trim();
  if (/^\d{2}:\d{2}$/.test(trimmed)) return `${trimmed}:00`;
  return trimmed;
}
