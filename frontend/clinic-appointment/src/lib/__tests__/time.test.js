import { describe, expect, it } from "vitest";
import {
  addDays,
  clinicDayRangeUtc,
  formatDate,
  formatDateTime,
  formatTime,
  mondayOfWeek,
  parseUtc,
  todayInClinic,
} from "../time";

describe("time helpers (Africa/Addis_Ababa)", () => {
  it("parseUtc appends Z when timezone designator is missing", () => {
    const withZ = parseUtc("2026-12-02T09:30:00Z");
    const withoutZ = parseUtc("2026-12-02T09:30:00");
    expect(withZ).not.toBeNull();
    expect(withoutZ).not.toBeNull();
    expect(withoutZ.toISOString()).toBe("2026-12-02T09:30:00.000Z");
    expect(withZ.getTime()).toBe(withoutZ.getTime());
    expect(parseUtc(null)).toBeNull();
    expect(parseUtc("")).toBeNull();
  });

  it("formats UTC timestamps in Africa/Addis_Ababa (+03:00)", () => {
    expect(formatTime("2026-12-02T06:30:00Z")).toBe("9:30 AM");
    expect(formatDate("2026-12-02")).toBe("Dec 2, 2026");
    expect(formatDateTime("2026-12-02T06:30:00")).toBe("Dec 2, 2026, 9:30 AM");
  });

  it("todayInClinic returns YYYY-MM-DD", () => {
    expect(todayInClinic()).toMatch(/^\d{4}-\d{2}-\d{2}$/);
  });

  it("addDays performs pure calendar arithmetic across month/year boundaries", () => {
    expect(addDays("2026-12-02", 60)).toBe("2027-01-31");
    expect(addDays("2026-03-01", -1)).toBe("2026-02-28");
  });

  it("clinicDayRangeUtc returns UTC bounds covering the clinic calendar day", () => {
    const { fromUtc, toUtc } = clinicDayRangeUtc("2026-12-02");
    expect(fromUtc).toBe("2026-12-01T21:00:00.000Z");
    expect(toUtc).toBe("2026-12-02T20:59:59.999Z");
  });

  it("mondayOfWeek resolves Monday for any day of week", () => {
    expect(mondayOfWeek("2026-12-02")).toBe("2026-11-30");
    expect(mondayOfWeek("2026-12-06")).toBe("2026-11-30");
    expect(mondayOfWeek("2026-11-30")).toBe("2026-11-30");
  });
});
