import { apiFetch } from "../api";

export function getAuditLogs(params = {}) {
  return apiFetch("/audit-logs", {
    method: "GET",
    params: {
      userId: params.userId,
      action: params.action,
      entityName: params.entityName,
      entityId: params.entityId,
      fromUtc: params.fromUtc,
      toUtc: params.toUtc,
      page: params.page ?? 1,
      pageSize: params.pageSize ?? 50,
    },
  });
}
