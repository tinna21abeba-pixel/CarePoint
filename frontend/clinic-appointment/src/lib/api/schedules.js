import { apiFetch } from "../api";

export function getDoctorSchedules(doctorId, params = {}) {
  return apiFetch(`/doctors/${doctorId}/schedules`, {
    method: "GET",
    params: {
      includeInactive: params.includeInactive ?? false,
    },
  });
}

export function createDoctorSchedule(doctorId, payload) {
  return apiFetch(`/doctors/${doctorId}/schedules`, {
    method: "POST",
    body: payload,
  });
}

export function updateDoctorSchedule(doctorId, scheduleId, payload) {
  return apiFetch(`/doctors/${doctorId}/schedules/${scheduleId}`, {
    method: "PUT",
    body: payload,
  });
}

export function deleteDoctorSchedule(doctorId, scheduleId) {
  return apiFetch(`/doctors/${doctorId}/schedules/${scheduleId}`, {
    method: "DELETE",
  });
}

export function getDoctorDaysOff(doctorId) {
  return apiFetch(`/doctors/${doctorId}/days-off`, { method: "GET" });
}

export function addDoctorDayOff(doctorId, payload) {
  return apiFetch(`/doctors/${doctorId}/days-off`, {
    method: "POST",
    body: payload,
  });
}

export function deleteDoctorDayOff(doctorId, dayOffId) {
  return apiFetch(`/doctors/${doctorId}/days-off/${dayOffId}`, {
    method: "DELETE",
  });
}

export function getMyDailyAgenda(params = {}) {
  return apiFetch("/doctors/me/agenda/daily", {
    method: "GET",
    params: {
      date: params.date,
    },
  });
}

export function getMyWeeklyAgenda(params = {}) {
  return apiFetch("/doctors/me/agenda/weekly", {
    method: "GET",
    params: {
      weekStartDate: params.weekStartDate,
    },
  });
}

export function getDoctorDailyAgenda(doctorId, params = {}) {
  return apiFetch(`/doctors/${doctorId}/agenda/daily`, {
    method: "GET",
    params: {
      date: params.date,
    },
  });
}

export function getDoctorWeeklyAgenda(doctorId, params = {}) {
  return apiFetch(`/doctors/${doctorId}/agenda/weekly`, {
    method: "GET",
    params: {
      weekStartDate: params.weekStartDate,
    },
  });
}
