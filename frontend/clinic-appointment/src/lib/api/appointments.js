import { apiFetch } from "../api";

export function bookAppointment(payload) {
  return apiFetch("/appointments", {
    method: "POST",
    body: payload,
  });
}

export function getAppointments(params = {}) {
  return apiFetch("/appointments", {
    method: "GET",
    params: {
      status: params.status,
      doctorId: params.doctorId,
      patientId: params.patientId,
      fromUtc: params.fromUtc,
      toUtc: params.toUtc,
    },
  });
}

export function getAppointmentById(appointmentId) {
  return apiFetch(`/appointments/${appointmentId}`, { method: "GET" });
}

export function cancelAppointment(appointmentId, payload = {}) {
  return apiFetch(`/appointments/${appointmentId}/cancel`, {
    method: "POST",
    body: payload,
  });
}

export function rescheduleAppointment(appointmentId, payload) {
  return apiFetch(`/appointments/${appointmentId}/reschedule`, {
    method: "POST",
    body: payload,
  });
}

export function checkInAppointment(appointmentId) {
  return apiFetch(`/appointments/${appointmentId}/check-in`, {
    method: "POST",
  });
}

export function completeAppointment(appointmentId) {
  return apiFetch(`/appointments/${appointmentId}/complete`, {
    method: "POST",
  });
}

export function markAppointmentNoShow(appointmentId) {
  return apiFetch(`/appointments/${appointmentId}/no-show`, {
    method: "POST",
  });
}
