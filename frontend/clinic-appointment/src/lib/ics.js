import { parseUtc } from "./time";

function formatIcsUtc(date) {
  const pad = (n) => String(n).padStart(2, "0");
  return (
    date.getUTCFullYear() +
    pad(date.getUTCMonth() + 1) +
    pad(date.getUTCDate()) +
    "T" +
    pad(date.getUTCHours()) +
    pad(date.getUTCMinutes()) +
    pad(date.getUTCSeconds()) +
    "Z"
  );
}

function escapeIcsText(text) {
  return String(text || "")
    .replace(/\\/g, "\\\\")
    .replace(/;/g, "\\;")
    .replace(/,/g, "\\,")
    .replace(/\r?\n/g, "\\n");
}

export function downloadAppointmentIcs(appointment) {
  const start = parseUtc(appointment.startTimeUtc);
  const end = parseUtc(appointment.endTimeUtc);
  if (!start || !end) return;

  const summary = `Clinic appointment with ${appointment.doctorName}`;
  const descriptionParts = [];
  if (appointment.specialtyName) {
    descriptionParts.push(`Specialty: ${appointment.specialtyName}`);
  }
  if (appointment.visitReason) {
    descriptionParts.push(`Reason: ${appointment.visitReason}`);
  }

  const lines = [
    "BEGIN:VCALENDAR",
    "VERSION:2.0",
    "PRODID:-//CarePoint Clinic//Appointment System//EN",
    "CALSCALE:GREGORIAN",
    "BEGIN:VEVENT",
    `UID:${appointment.appointmentId || Date.now()}@carepoint.local`,
    `DTSTAMP:${formatIcsUtc(new Date())}`,
    `DTSTART:${formatIcsUtc(start)}`,
    `DTEND:${formatIcsUtc(end)}`,
    `SUMMARY:${escapeIcsText(summary)}`,
    `DESCRIPTION:${escapeIcsText(descriptionParts.join(" | ") || "CarePoint Clinic visit")}`,
    "LOCATION:CarePoint Clinic",
    "END:VEVENT",
    "END:VCALENDAR",
  ];

  const blob = new Blob([lines.join("\r\n")], {
    type: "text/calendar;charset=utf-8",
  });
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = `carepoint-appointment-${appointment.appointmentId || "visit"}.ics`;
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  URL.revokeObjectURL(url);
}
