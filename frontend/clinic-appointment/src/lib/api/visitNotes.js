import { apiFetch } from "../api";

export function getMyVisitNotes() {
  return apiFetch("/visit-notes/me", { method: "GET" });
}

export function getVisitNoteByAppointmentId(appointmentId) {
  return apiFetch(`/visit-notes/by-appointment/${appointmentId}`, {
    method: "GET",
  });
}

export function getVisitNoteById(visitNoteId) {
  return apiFetch(`/visit-notes/${visitNoteId}`, { method: "GET" });
}

export function createVisitNote(payload) {
  return apiFetch("/visit-notes", {
    method: "POST",
    body: payload,
  });
}

export function updateVisitNote(visitNoteId, payload) {
  return apiFetch(`/visit-notes/${visitNoteId}`, {
    method: "PUT",
    body: payload,
  });
}
