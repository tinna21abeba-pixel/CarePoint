import { apiFetch } from "../api";

export function getStaffAccounts(params = {}) {
  return apiFetch("/staff", {
    method: "GET",
    params: {
      role: params.role,
    },
  });
}

export function createStaffAccount(payload) {
  return apiFetch("/staff", {
    method: "POST",
    body: payload,
  });
}

export function updateStaffStatus(userId, payload) {
  return apiFetch(`/staff/${userId}/status`, {
    method: "PATCH",
    body: payload,
  });
}
