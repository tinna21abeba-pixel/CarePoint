import { apiFetch } from "../api";

export function registerPatient(payload) {
  return apiFetch("/auth/register", {
    method: "POST",
    body: payload,
  });
}

export function login(payload) {
  return apiFetch("/auth/login", {
    method: "POST",
    body: payload,
    skipAuthRedirect: true,
  });
}

export function logout() {
  return apiFetch("/auth/logout", {
    method: "POST",
  });
}

export function getMe() {
  return apiFetch("/auth/me", {
    method: "GET",
    skipAuthRedirect: true,
  });
}
