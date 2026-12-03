"use client";

import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import {
  Bar,
  BarChart,
  CartesianGrid,
  Legend,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { BellRing } from "lucide-react";
import Card from "@/components/ui/Card";
import Button from "@/components/ui/Button";
import Input from "@/components/ui/Input";
import Select from "@/components/ui/Select";
import Skeleton from "@/components/ui/Skeleton";
import ErrorState from "@/components/ui/ErrorState";
import { useToast } from "@/components/ui/Toast";
import { getReportSummary } from "@/lib/api/reports";
import { getDoctors } from "@/lib/api/doctors";
import { processDueNotifications } from "@/lib/api/notifications";
import { addDays, todayInClinic } from "@/lib/time";

export default function AdminDashboardPage() {
  const toast = useToast();
  const [today] = useState(() => todayInClinic());
  const [fromDate, setFromDate] = useState(() => addDays(todayInClinic(), -29));
  const [toDate, setToDate] = useState(() => todayInClinic());
  const [doctorId, setDoctorId] = useState("");

  const [dispatching, setDispatching] = useState(false);
  const [dispatchSummary, setDispatchSummary] = useState(null);

  const doctorsQuery = useQuery({
    queryKey: ["doctors", "admin-filter"],
    queryFn: () => getDoctors({ includeInactive: true }),
  });

  const reportQuery = useQuery({
    queryKey: ["reports", "summary", { fromDate, toDate, doctorId }],
    queryFn: () =>
      getReportSummary({
        fromDate: fromDate || undefined,
        toDate: toDate || undefined,
        doctorId: doctorId || undefined,
      }),
  });

  const handleProcessDue = async () => {
    setDispatching(true);
    try {
      const summary = await processDueNotifications();
      setDispatchSummary(summary);
      toast.success(
        `Processed ${summary.processedCount} reminders (${summary.sentCount} sent).`
      );
    } catch (err) {
      toast.error(err?.message || "Unable to process due reminders.");
    } finally {
      setDispatching(false);
    }
  };

  const report = reportQuery.data;
  const doctors = doctorsQuery.data || [];

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
            Clinic Operations &amp; Reports
          </h1>
          <p className="mt-1 text-sm text-muted">
            Monitor appointment volume, doctor utilization, and patient growth.
          </p>
        </div>

        <Button
          type="button"
          variant="secondary"
          size="sm"
          loading={dispatching}
          onClick={handleProcessDue}
        >
          <span className="inline-flex items-center gap-1.5">
            <BellRing className="h-4 w-4 text-primary" aria-hidden="true" />
            <span>Send due reminders now</span>
          </span>
        </Button>
      </div>

      {dispatchSummary && (
        <div
          role="status"
          className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-blue-200 bg-sky-50 px-4 py-3 text-xs text-navy"
        >
          <div className="flex flex-wrap gap-4 font-semibold">
            <span>Processed: {dispatchSummary.processedCount}</span>
            <span className="text-emerald-700">
              Sent: {dispatchSummary.sentCount}
            </span>
            <span className="text-danger">
              Failed: {dispatchSummary.failedCount}
            </span>
            <span className="text-muted">
              Cancelled: {dispatchSummary.cancelledCount}
            </span>
          </div>
          <button
            type="button"
            onClick={() => setDispatchSummary(null)}
            className="font-semibold text-primary hover:underline cursor-pointer"
          >
            Dismiss
          </button>
        </div>
      )}

      <Card padding="md" className="rounded-3xl">
        <div className="grid gap-4 sm:grid-cols-3">
          <Input
            label="From Date"
            type="date"
            max={toDate || today}
            value={fromDate}
            onChange={(e) => setFromDate(e.target.value)}
          />
          <Input
            label="To Date"
            type="date"
            min={fromDate}
            value={toDate}
            onChange={(e) => setToDate(e.target.value)}
          />
          <Select
            label="Doctor"
            value={doctorId}
            onChange={(e) => setDoctorId(e.target.value)}
          >
            <option value="">All doctors</option>
            {doctors.map((doc) => (
              <option key={doc.doctorId} value={doc.doctorId}>
                {doc.fullName}
              </option>
            ))}
          </Select>
        </div>
      </Card>

      {reportQuery.isLoading ? (
        <div className="space-y-4">
          <div className="grid grid-cols-2 gap-4 lg:grid-cols-5">
            {Array.from({ length: 5 }).map((_, idx) => (
              <Skeleton key={idx} className="h-24 rounded-2xl" />
            ))}
          </div>
          <Skeleton className="h-80 rounded-3xl" />
        </div>
      ) : reportQuery.isError || !report ? (
        <ErrorState
          title="Could not load clinic reports"
          message={reportQuery.error?.message}
          onRetry={() => reportQuery.refetch()}
        />
      ) : (
        <>
          <div className="grid grid-cols-2 gap-3 sm:gap-4 lg:grid-cols-5">
            <Card padding="sm" className="rounded-2xl">
              <p className="text-xs font-semibold text-muted">
                Total Appointments
              </p>
              <p className="mt-1 text-2xl font-extrabold text-navy">
                {report.totalAppointments}
              </p>
            </Card>
            <Card padding="sm" className="rounded-2xl">
              <p className="text-xs font-semibold text-muted">Completed</p>
              <p className="mt-1 text-2xl font-extrabold text-emerald-600">
                {report.completedAppointments}
              </p>
            </Card>
            <Card padding="sm" className="rounded-2xl">
              <p className="text-xs font-semibold text-muted">
                Cancellation Rate
              </p>
              <p className="mt-1 text-2xl font-extrabold text-danger">
                {Number(report.cancellationRatePercent).toFixed(1)}%
              </p>
            </Card>
            <Card padding="sm" className="rounded-2xl">
              <p className="text-xs font-semibold text-muted">No-show Rate</p>
              <p className="mt-1 text-2xl font-extrabold text-amber-600">
                {Number(report.noShowRatePercent).toFixed(1)}%
              </p>
            </Card>
            <Card padding="sm" className="col-span-2 rounded-2xl lg:col-span-1">
              <p className="text-xs font-semibold text-muted">New Patients</p>
              <p className="mt-1 text-2xl font-extrabold text-primary">
                {report.newPatientsCount}
              </p>
            </Card>
          </div>

          <Card padding="md" className="rounded-3xl">
            <h2 className="text-lg font-bold text-navy">
              Appointments Per Day
            </h2>
            <p className="text-xs text-muted">Stacked by appointment status</p>
            <div className="mt-4 h-72 w-full min-w-0">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={report.appointmentsPerDay}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#E6F0FF" />
                  <XAxis dataKey="date" tick={{ fontSize: 11, fill: "#3F4B66" }} />
                  <YAxis allowDecimals={false} tick={{ fontSize: 11, fill: "#3F4B66" }} />
                  <Tooltip />
                  <Legend wrapperStyle={{ fontSize: 12 }} />
                  <Bar
                    dataKey="confirmedCount"
                    name="Confirmed"
                    stackId="status"
                    fill="#1565D8"
                  />
                  <Bar
                    dataKey="checkedInCount"
                    name="Checked in"
                    stackId="status"
                    fill="#F59E0B"
                  />
                  <Bar
                    dataKey="completedCount"
                    name="Completed"
                    stackId="status"
                    fill="#10B981"
                  />
                  <Bar
                    dataKey="cancelledCount"
                    name="Cancelled"
                    stackId="status"
                    fill="#EF4444"
                  />
                  <Bar
                    dataKey="noShowCount"
                    name="No-show"
                    stackId="status"
                    fill="#94A3B8"
                  />
                </BarChart>
              </ResponsiveContainer>
            </div>
          </Card>

          <div className="grid gap-6 lg:grid-cols-2">
            <Card padding="md" className="rounded-3xl">
              <h2 className="text-lg font-bold text-navy">Busiest Doctors</h2>
              <p className="text-xs text-muted">
                Total vs completed appointments
              </p>
              <div className="mt-4 h-72 w-full min-w-0">
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart
                    data={report.busiestDoctors}
                    layout="vertical"
                    margin={{ left: 16 }}
                  >
                    <CartesianGrid strokeDasharray="3 3" stroke="#E6F0FF" />
                    <XAxis
                      type="number"
                      allowDecimals={false}
                      tick={{ fontSize: 11, fill: "#3F4B66" }}
                    />
                    <YAxis
                      type="category"
                      dataKey="doctorName"
                      width={120}
                      tick={{ fontSize: 11, fill: "#0B1B3F" }}
                    />
                    <Tooltip />
                    <Legend wrapperStyle={{ fontSize: 12 }} />
                    <Bar
                      dataKey="totalAppointments"
                      name="Total"
                      fill="#1565D8"
                      radius={[0, 6, 6, 0]}
                    />
                    <Bar
                      dataKey="completedAppointments"
                      name="Completed"
                      fill="#1E63F0"
                      radius={[0, 6, 6, 0]}
                    />
                  </BarChart>
                </ResponsiveContainer>
              </div>
            </Card>

            <Card padding="md" className="rounded-3xl">
              <h2 className="text-lg font-bold text-navy">
                New Patients Per Day
              </h2>
              <p className="text-xs text-muted">
                Daily patient registrations and walk-ins
              </p>
              <div className="mt-4 h-72 w-full min-w-0">
                <ResponsiveContainer width="100%" height="100%">
                  <LineChart data={report.newPatientsPerDay}>
                    <CartesianGrid strokeDasharray="3 3" stroke="#E6F0FF" />
                    <XAxis dataKey="date" tick={{ fontSize: 11, fill: "#3F4B66" }} />
                    <YAxis
                      allowDecimals={false}
                      tick={{ fontSize: 11, fill: "#3F4B66" }}
                    />
                    <Tooltip />
                    <Line
                      type="monotone"
                      dataKey="count"
                      name="New Patients"
                      stroke="#1565D8"
                      strokeWidth={2.5}
                      dot={{ r: 3, fill: "#1E63F0" }}
                    />
                  </LineChart>
                </ResponsiveContainer>
              </div>
            </Card>
          </div>
        </>
      )}
    </div>
  );
}
