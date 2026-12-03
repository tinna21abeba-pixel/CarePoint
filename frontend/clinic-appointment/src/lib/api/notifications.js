import { apiFetch } from "../api";

export function getMyNotifications() {
  return apiFetch("/notifications/me", { method: "GET" });
}

export function getAppointmentNotifications(appointmentId) {
  return apiFetch(`/notifications/appointment/${appointmentId}`, {
    method: "GET",
  });
}

export function processDueNotifications() {
  return apiFetch("/notifications/process-due", {
    method: "POST",
  });
}
