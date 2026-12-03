import { apiFetch } from "../api";

export function getSpecialties(params = {}) {
  return apiFetch("/specialties", {
    method: "GET",
    params: {
      includeInactive: params.includeInactive ?? false,
    },
  });
}

export function getSpecialtyById(specialtyId) {
  return apiFetch(`/specialties/${specialtyId}`, { method: "GET" });
}

export function createSpecialty(payload) {
  return apiFetch("/specialties", {
    method: "POST",
    body: payload,
  });
}

export function updateSpecialty(specialtyId, payload) {
  return apiFetch(`/specialties/${specialtyId}`, {
    method: "PUT",
    body: payload,
  });
}

export function deactivateSpecialty(specialtyId) {
  return apiFetch(`/specialties/${specialtyId}/deactivate`, {
    method: "PATCH",
  });
}

export function deleteSpecialty(specialtyId) {
  return apiFetch(`/specialties/${specialtyId}`, {
    method: "DELETE",
  });
}
