import { apiFetch } from "../api";

export function getMyProfile() {
  return apiFetch("/patients/me", { method: "GET" });
}

export function updateMyProfile(payload) {
  return apiFetch("/patients/me", {
    method: "PUT",
    body: payload,
  });
}

export function getMyDependents() {
  return apiFetch("/patients/me/dependents", { method: "GET" });
}

export function addDependent(payload) {
  return apiFetch("/patients/me/dependents", {
    method: "POST",
    body: payload,
  });
}

export function updateDependent(dependentId, payload) {
  return apiFetch(`/patients/me/dependents/${dependentId}`, {
    method: "PUT",
    body: payload,
  });
}

export function removeDependent(dependentId) {
  return apiFetch(`/patients/me/dependents/${dependentId}`, {
    method: "DELETE",
  });
}

export function getMyVisitHistory() {
  return apiFetch("/patients/me/visit-history", { method: "GET" });
}

export function registerWalkInPatient(payload) {
  return apiFetch("/patients/walk-in", {
    method: "POST",
    body: payload,
  });
}

export function getPatientById(patientId) {
  return apiFetch(`/patients/${patientId}`, { method: "GET" });
}

export function getPatientVisitHistory(patientId) {
  return apiFetch(`/patients/${patientId}/visit-history`, { method: "GET" });
}
