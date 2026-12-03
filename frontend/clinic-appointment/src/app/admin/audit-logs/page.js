"use client";

import { useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import Card from "@/components/ui/Card";
import Input from "@/components/ui/Input";
import Pill from "@/components/ui/Pill";
import Button from "@/components/ui/Button";
import Pagination from "@/components/ui/Pagination";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import { getAuditLogs } from "@/lib/api/auditLogs";
import { clinicDayRangeUtc, formatDateTime } from "@/lib/time";

const PAGE_SIZE = 50;

export default function AdminAuditLogsPage() {
  const [action, setAction] = useState("");
  const [entityName, setEntityName] = useState("");
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");
  const [page, setPage] = useState(1);

  const fromUtc = useMemo(
    () => (fromDate ? clinicDayRangeUtc(fromDate).fromUtc : undefined),
    [fromDate]
  );
  const toUtc = useMemo(
    () => (toDate ? clinicDayRangeUtc(toDate).toUtc : undefined),
    [toDate]
  );

  const logsQuery = useQuery({
    queryKey: [
      "audit-logs",
      {
        action: action.trim() || undefined,
        entityName: entityName.trim() || undefined,
        fromUtc,
        toUtc,
        page,
      },
    ],
    queryFn: () =>
      getAuditLogs({
        action: action.trim() || undefined,
        entityName: entityName.trim() || undefined,
        fromUtc,
        toUtc,
        page,
        pageSize: PAGE_SIZE,
      }),
  });

  const data = logsQuery.data;
  const items = data?.items || [];

  const handleClear = () => {
    setAction("");
    setEntityName("");
    setFromDate("");
    setToDate("");
    setPage(1);
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
          Audit Logs
        </h1>
        <p className="mt-1 text-sm text-muted">
          Review security and operational events recorded across CarePoint.
        </p>
      </div>

      <Card padding="md" className="rounded-3xl">
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <Input
            label="Action"
            placeholder="e.g. Login, BookAppointment"
            value={action}
            onChange={(e) => {
              setAction(e.target.value);
              setPage(1);
            }}
          />
          <Input
            label="Entity Name"
            placeholder="e.g. Appointment, Doctor"
            value={entityName}
            onChange={(e) => {
              setEntityName(e.target.value);
              setPage(1);
            }}
          />
          <Input
            label="From Date"
            type="date"
            value={fromDate}
            onChange={(e) => {
              setFromDate(e.target.value);
              setPage(1);
            }}
          />
          <Input
            label="To Date"
            type="date"
            value={toDate}
            onChange={(e) => {
              setToDate(e.target.value);
              setPage(1);
            }}
          />
        </div>
        {(action || entityName || fromDate || toDate) && (
          <div className="mt-3 flex justify-end">
            <Button type="button" variant="ghost" size="sm" onClick={handleClear}>
              Clear filters
            </Button>
          </div>
        )}
      </Card>

      {logsQuery.isLoading ? (
        <Skeleton className="h-72 rounded-3xl" />
      ) : logsQuery.isError ? (
        <ErrorState
          title="Could not load audit logs"
          message={logsQuery.error?.message}
          onRetry={() => logsQuery.refetch()}
        />
      ) : items.length === 0 ? (
        <EmptyState
          title="No audit log entries found"
          description="Try adjusting your filters or date range."
        />
      ) : (
        <>
          <Card padding="none" className="overflow-hidden rounded-3xl">
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left text-xs sm:text-sm">
                <thead className="border-b border-blue-100 bg-sky-50/70 text-xs font-bold uppercase tracking-wide text-navy">
                  <tr>
                    <th className="px-4 py-3">Timestamp</th>
                    <th className="px-4 py-3">Actor</th>
                    <th className="px-4 py-3">Action</th>
                    <th className="px-4 py-3">Entity</th>
                    <th className="px-4 py-3">Details</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-blue-50">
                  {items.map((log) => (
                    <tr key={log.auditLogId} className="hover:bg-sky-50/30">
                      <td className="whitespace-nowrap px-4 py-3 font-medium text-navy">
                        {formatDateTime(log.createdAtUtc)}
                      </td>
                      <td className="px-4 py-3">
                        <p className="font-semibold text-navy">
                          {log.userFullName || "System"}
                        </p>
                        {log.userRole && (
                          <span className="text-[11px] text-muted">
                            {log.userRole}
                          </span>
                        )}
                      </td>
                      <td className="px-4 py-3">
                        <Pill variant="soft">{log.action}</Pill>
                      </td>
                      <td className="px-4 py-3 text-navy">
                        <span className="font-semibold">{log.entityName}</span>
                        {log.entityId && (
                          <span className="block max-w-[140px] truncate text-[11px] text-muted">
                            {log.entityId}
                          </span>
                        )}
                      </td>
                      <td className="max-w-xs px-4 py-3 text-xs text-muted">
                        {log.details || "—"}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </Card>

          <Pagination
            page={data?.page || page}
            pageSize={data?.pageSize || PAGE_SIZE}
            totalCount={data?.totalCount || 0}
            onPageChange={setPage}
          />
        </>
      )}
    </div>
  );
}
