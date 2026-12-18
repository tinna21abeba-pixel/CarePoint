import { apiFetch } from "../api";

export function getDoctors(params = {}) {
  return apiFetch("/doctors", {
    method: "GET",
    params: {
      name: params.name,
      specialtyId: params.specialtyId,
      includeInactive: params.includeInactive ?? false,
    },
  });
}

export function getDoctorById(doctorId) {
  return apiFetch(`/doctors/${doctorId}`, { method: "GET" });
}

export function createDoctor(payload) {
  return apiFetch("/doctors", {
    method: "POST",
    body: payload,
  });
}

export function updateDoctor(doctorId, payload) {
  return apiFetch(`/doctors/${doctorId}`, {
    method: "PUT",
    body: payload,
  });
}

export function uploadDoctorPhoto(file) {
  const formData = new FormData();
  formData.append("file", file);
  return apiFetch("/doctors/photo", {
    method: "POST",
    body: formData,
  });
}

export function getDoctorAvailableSlots(doctorId, params) {
  return apiFetch(`/doctors/${doctorId}/available-slots`, {
    method: "GET",
    params: {
      date: params.date,
      patientId: params.patientId,
    },
  });
}
