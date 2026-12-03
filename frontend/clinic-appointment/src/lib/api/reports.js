import { apiFetch } from "../api";

export function getReportSummary(params = {}) {
  return apiFetch("/reports/summary", {
    method: "GET",
    params: {
      fromDate: params.fromDate,
      toDate: params.toDate,
      doctorId: params.doctorId,
    },
  });
}
