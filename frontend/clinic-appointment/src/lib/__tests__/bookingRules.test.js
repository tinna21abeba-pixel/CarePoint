import { describe, expect, it } from "vitest";
import {
  CANCEL_CUTOFF_MESSAGE,
  canPatientModifyAppointment,
  getBookingDateLimits,
  isDateWithinBookingWindow,
  isWithinCancelCutoff,
} from "../bookingRules";

describe("2-hour cancel/reschedule cut-off helper", () => {
  const baseNow = Date.parse("2026-12-02T10:00:00Z");

  it("blocks modifications when less than 2 hours remain", () => {
    const startUtc = "2026-12-02T11:59:59Z";
    expect(isWithinCancelCutoff(startUtc, baseNow)).toBe(true);

    const check = canPatientModifyAppointment(
      { status: "Confirmed", startTimeUtc: startUtc },
      baseNow
    );
    expect(check.allowed).toBe(false);
    expect(check.insideCutoff).toBe(true);
    expect(check.reason).toBe(CANCEL_CUTOFF_MESSAGE);
  });

  it("allows modifications at exactly 2 hours or more before start", () => {
    const exactTwoHours = "2026-12-02T12:00:00Z";
    expect(isWithinCancelCutoff(exactTwoHours, baseNow)).toBe(false);

    const check = canPatientModifyAppointment(
      { status: "Confirmed", startTimeUtc: exactTwoHours },
      baseNow
    );
    expect(check.allowed).toBe(true);
    expect(check.insideCutoff).toBe(false);
    expect(check.reason).toBeNull();
  });

  it("disallows modifications for non-Confirmed appointments", () => {
    const future = "2026-12-03T10:00:00Z";
    for (const status of ["CheckedIn", "Completed", "Cancelled", "NoShow"]) {
      const check = canPatientModifyAppointment(
        { status, startTimeUtc: future },
        baseNow
      );
      expect(check.allowed).toBe(false);
      expect(check.insideCutoff).toBe(false);
    }
  });
});

describe("booking date limits (today .. today + 60 days)", () => {
  const refToday = "2026-12-02";

  it("returns today as minDate and +60 days as maxDate", () => {
    expect(getBookingDateLimits(refToday)).toEqual({
      minDate: "2026-12-02",
      maxDate: "2027-01-31",
    });
  });

  it("validates dates inside and outside the 60-day booking window", () => {
    expect(isDateWithinBookingWindow("2026-12-01", refToday)).toBe(false);
    expect(isDateWithinBookingWindow("2026-12-02", refToday)).toBe(true);
    expect(isDateWithinBookingWindow("2027-01-31", refToday)).toBe(true);
    expect(isDateWithinBookingWindow("2027-02-01", refToday)).toBe(false);
    expect(isDateWithinBookingWindow("", refToday)).toBe(false);
  });
});
