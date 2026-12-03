import { CANCEL_CUTOFF_HOURS, MAX_BOOKING_DAYS } from "./config";
import { addDays, parseUtc, todayInClinic } from "./time";

export const CANCEL_CUTOFF_MS = CANCEL_CUTOFF_HOURS * 60 * 60 * 1000;
export const CANCEL_CUTOFF_MESSAGE =
  "Less than 2 hours left. Please contact the reception desk.";

export function isWithinCancelCutoff(startTimeUtc, nowMs = Date.now()) {
  const start = parseUtc(startTimeUtc);
  if (!start) return true;
  return start.getTime() - nowMs < CANCEL_CUTOFF_MS;
}

export function canPatientModifyAppointment(appointment, nowMs = Date.now()) {
  if (!appointment || appointment.status !== "Confirmed") {
    return { allowed: false, insideCutoff: false, reason: null };
  }

  const insideCutoff = isWithinCancelCutoff(appointment.startTimeUtc, nowMs);
  if (insideCutoff) {
    return {
      allowed: false,
      insideCutoff: true,
      reason: CANCEL_CUTOFF_MESSAGE,
    };
  }

  return { allowed: true, insideCutoff: false, reason: null };
}

export function getBookingDateLimits(referenceDate = todayInClinic()) {
  return {
    minDate: referenceDate,
    maxDate: addDays(referenceDate, MAX_BOOKING_DAYS),
  };
}

export function isDateWithinBookingWindow(
  isoDate,
  referenceDate = todayInClinic()
) {
  if (!isoDate || !/^\d{4}-\d{2}-\d{2}$/.test(isoDate)) return false;
  const { minDate, maxDate } = getBookingDateLimits(referenceDate);
  return isoDate >= minDate && isoDate <= maxDate;
}
