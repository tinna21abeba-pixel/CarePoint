"use client";

import { useMemo, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Search } from "lucide-react";
import Card from "@/components/ui/Card";
import Button from "@/components/ui/Button";
import Select from "@/components/ui/Select";
import StatusBadge from "@/components/ui/StatusBadge";
import Modal from "@/components/ui/Modal";
import Textarea from "@/components/ui/Textarea";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import SlotPicker from "@/components/booking/SlotPicker";
import { useToast } from "@/components/ui/Toast";
import {
  cancelAppointment,
  checkInAppointment,
  getAppointments,
  rescheduleAppointment,
} from "@/lib/api/appointments";
import { getDoctors } from "@/lib/api/doctors";
import {
  clinicDayRangeUtc,
  formatDate,
  formatTime,
  parseUtc,
  todayInClinic,
} from "@/lib/time";

export default function ReceptionDashboardPage() {
  const queryClient = useQueryClient();
  const toast = useToast();

  const [today] = useState(() => todayInClinic());
  const { fromUtc, toUtc } = useMemo(() => clinicDayRangeUtc(today), [today]);

  const [statusFilter, setStatusFilter] = useState("");
  const [doctorFilter, setDoctorFilter] = useState("");
  const [patientSearch, setPatientSearch] = useState("");
  const [checkingInId, setCheckingInId] = useState(null);

  const [cancellingAppt, setCancellingAppt] = useState(null);
  const [cancelReason, setCancelReason] = useState("");
  const [cancelError, setCancelError] = useState("");
  const [cancelSubmitting, setCancelSubmitting] = useState(false);

  const [reschedulingAppt, setReschedulingAppt] = useState(null);
  const [rescheduleDate, setRescheduleDate] = useState(() => todayInClinic());
  const [rescheduleSlot, setRescheduleSlot] = useState(null);
  const [rescheduleError, setRescheduleError] = useState("");
  const [rescheduleSubmitting, setRescheduleSubmitting] = useState(false);

  const doctorsQuery = useQuery({
    queryKey: ["doctors", "reception-filter"],
    queryFn: () => getDoctors(),
  });

  const appointmentsQuery = useQuery({
    queryKey: ["appointments", "reception-today", fromUtc, toUtc],
    queryFn: () => getAppointments({ fromUtc, toUtc }),
  });

  const allToday = useMemo(() => {
    return [...(appointmentsQuery.data || [])].sort(
      (a, b) =>
        (parseUtc(a.startTimeUtc)?.getTime() || 0) -
        (parseUtc(b.startTimeUtc)?.getTime() || 0)
    );
  }, [appointmentsQuery.data]);

  const counts = useMemo(() => {
    let waiting = 0;
    let completed = 0;
    for (const appt of allToday) {
      if (appt.status === "CheckedIn") waiting += 1;
      else if (appt.status === "Completed") completed += 1;
    }
    return {
      total: allToday.length,
      waiting,
      completed,
    };
  }, [allToday]);

  const filtered = useMemo(() => {
    const searchTerm = patientSearch.trim().toLowerCase();
    return allToday.filter((appt) => {
      if (statusFilter && appt.status !== statusFilter) return false;
      if (doctorFilter && appt.doctorId !== doctorFilter) return false;
      if (
        searchTerm &&
        !appt.patientName.toLowerCase().includes(searchTerm)
      ) {
        return false;
      }
      return true;
    });
  }, [allToday, statusFilter, doctorFilter, patientSearch]);

  const handleCheckIn = async (appointmentId) => {
    setCheckingInId(appointmentId);
    try {
      await checkInAppointment(appointmentId);
      queryClient.invalidateQueries({ queryKey: ["appointments"] });
      toast.success("Patient checked in.");
    } catch (err) {
      toast.error(err?.message || "Unable to check in patient.");
    } finally {
      setCheckingInId(null);
    }
  };

  const handleConfirmCancel = async (e) => {
    e.preventDefault();
    if (!cancellingAppt) return;
    setCancelError("");
    setCancelSubmitting(true);
    try {
      await cancelAppointment(cancellingAppt.appointmentId, {
        ...(cancelReason.trim()
          ? { cancellationReason: cancelReason.trim() }
          : {}),
      });
      setCancellingAppt(null);
      setCancelReason("");
      queryClient.invalidateQueries({ queryKey: ["appointments"] });
      toast.success("Appointment cancelled.");
    } catch (err) {
      setCancelError(err?.message || "Unable to cancel appointment.");
    } finally {
      setCancelSubmitting(false);
    }
  };

  const handleConfirmReschedule = async () => {
    if (!reschedulingAppt || !rescheduleSlot) return;
    setRescheduleError("");
    setRescheduleSubmitting(true);
    try {
      await rescheduleAppointment(reschedulingAppt.appointmentId, {
        newStartTimeUtc: rescheduleSlot.startTimeUtc,
      });
      setReschedulingAppt(null);
      setRescheduleSlot(null);
      queryClient.invalidateQueries({ queryKey: ["appointments"] });
      toast.success("Appointment rescheduled.");
    } catch (err) {
      setRescheduleError(err?.message || "Unable to reschedule appointment.");
    } finally {
      setRescheduleSubmitting(false);
    }
  };

  const doctors = doctorsQuery.data || [];

  const renderActions = (appt) => {
    if (appt.status !== "Confirmed") {
      return <span className="text-xs text-muted">No actions</span>;
    }

    return (
      <div className="flex flex-wrap gap-1.5">
        <Button
          type="button"
          variant="primary"
          size="sm"
          loading={checkingInId === appt.appointmentId}
          onClick={() => handleCheckIn(appt.appointmentId)}
        >
          Check in
        </Button>
        <Button
          type="button"
          variant="secondary"
          size="sm"
          onClick={() => {
            setRescheduleError("");
            setRescheduleDate(today);
            setRescheduleSlot(null);
            setReschedulingAppt(appt);
          }}
        >
          Reschedule
        </Button>
        <Button
          type="button"
          variant="danger"
          size="sm"
          onClick={() => {
            setCancelError("");
            setCancelReason("");
            setCancellingAppt(appt);
          }}
        >
          Cancel
        </Button>
      </div>
    );
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
            Today&apos;s Front Desk
          </h1>
          <p className="mt-1 text-sm text-muted">
            {formatDate(today)} · Check in arriving patients and manage today&apos;s
            queue.
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button href="/reception/walk-in" variant="secondary" size="sm">
            Register Walk-in
          </Button>
          <Button href="/reception/book" variant="primary" size="sm" rightArrow>
            Book Appointment
          </Button>
        </div>
      </div>

      <div className="grid grid-cols-3 gap-3 sm:gap-5">
        <Card padding="sm" className="rounded-2xl">
          <p className="text-xs font-semibold text-muted">Total Today</p>
          <p className="mt-1 text-2xl font-extrabold text-navy">
            {counts.total}
          </p>
        </Card>
        <Card padding="sm" className="rounded-2xl">
          <p className="text-xs font-semibold text-muted">Waiting</p>
          <p className="mt-1 text-2xl font-extrabold text-amber-600">
            {counts.waiting}
          </p>
        </Card>
        <Card padding="sm" className="rounded-2xl">
          <p className="text-xs font-semibold text-muted">Completed</p>
          <p className="mt-1 text-2xl font-extrabold text-emerald-600">
            {counts.completed}
          </p>
        </Card>
      </div>

      <Card padding="md" className="rounded-3xl">
        <div className="grid gap-3 sm:grid-cols-3">
          <div>
            <label
              htmlFor="reception-patient-search"
              className="mb-1.5 block text-sm font-semibold text-navy"
            >
              Patient Name
            </label>
            <div className="relative">
              <input
                id="reception-patient-search"
                type="search"
                value={patientSearch}
                onChange={(e) => setPatientSearch(e.target.value)}
                placeholder="Search patient..."
                className="w-full rounded-xl border border-blue-100 bg-white py-2.5 pr-9 pl-3.5 text-sm text-navy"
              />
              <Search
                className="pointer-events-none absolute top-1/2 right-3 h-4 w-4 -translate-y-1/2 text-muted"
                aria-hidden="true"
              />
            </div>
          </div>

          <Select
            label="Status"
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
          >
            <option value="">All statuses</option>
            <option value="Confirmed">Confirmed</option>
            <option value="CheckedIn">Checked in</option>
            <option value="Completed">Completed</option>
            <option value="Cancelled">Cancelled</option>
            <option value="NoShow">No-show</option>
          </Select>

          <Select
            label="Doctor"
            value={doctorFilter}
            onChange={(e) => setDoctorFilter(e.target.value)}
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

      {appointmentsQuery.isLoading ? (
        <div className="space-y-3">
          <Skeleton className="h-24 rounded-2xl" />
          <Skeleton className="h-24 rounded-2xl" />
        </div>
      ) : appointmentsQuery.isError ? (
        <ErrorState
          title="Could not load today's queue"
          message={appointmentsQuery.error?.message}
          onRetry={() => appointmentsQuery.refetch()}
        />
      ) : filtered.length === 0 ? (
        <EmptyState
          title="No appointments match"
          description="No clinic appointments found for today with the selected filters."
        />
      ) : (
        <>
          <Card padding="none" className="hidden overflow-hidden rounded-3xl md:block">
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left text-sm">
                <thead className="border-b border-blue-100 bg-sky-50/70 text-xs font-bold uppercase tracking-wide text-navy">
                  <tr>
                    <th className="px-5 py-3.5">Time</th>
                    <th className="px-5 py-3.5">Patient</th>
                    <th className="px-5 py-3.5">Doctor</th>
                    <th className="px-5 py-3.5">Status</th>
                    <th className="px-5 py-3.5">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-blue-50">
                  {filtered.map((appt) => (
                    <tr key={appt.appointmentId} className="hover:bg-sky-50/30">
                      <td className="whitespace-nowrap px-5 py-3.5 font-semibold text-navy">
                        {formatTime(appt.startTimeUtc)} –{" "}
                        {formatTime(appt.endTimeUtc)}
                      </td>
                      <td className="px-5 py-3.5 font-bold text-navy">
                        {appt.patientName}
                      </td>
                      <td className="px-5 py-3.5 text-muted">
                        {appt.doctorName}
                      </td>
                      <td className="px-5 py-3.5">
                        <StatusBadge status={appt.status} />
                      </td>
                      <td className="px-5 py-3.5">{renderActions(appt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </Card>

          <div className="space-y-3 md:hidden">
            {filtered.map((appt) => (
              <Card key={appt.appointmentId} padding="sm" className="space-y-3 rounded-2xl">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <p className="text-xs font-bold text-primary">
                      {formatTime(appt.startTimeUtc)} –{" "}
                      {formatTime(appt.endTimeUtc)}
                    </p>
                    <p className="text-base font-bold text-navy">
                      {appt.patientName}
                    </p>
                    <p className="text-xs text-muted">{appt.doctorName}</p>
                  </div>
                  <StatusBadge status={appt.status} />
                </div>
                <div>{renderActions(appt)}</div>
              </Card>
            ))}
          </div>
        </>
      )}

      <Modal
        open={Boolean(cancellingAppt)}
        onClose={() => setCancellingAppt(null)}
        title="Cancel Appointment"
      >
        {cancellingAppt && (
          <form onSubmit={handleConfirmCancel} className="space-y-4">
            <p className="text-sm text-muted">
              Cancel visit for{" "}
              <span className="font-bold text-navy">
                {cancellingAppt.patientName}
              </span>{" "}
              with {cancellingAppt.doctorName}?
            </p>
            <Textarea
              label="Reason (Optional)"
              placeholder="Optional cancellation note"
              maxLength={500}
              value={cancelReason}
              onChange={(e) => setCancelReason(e.target.value)}
            />
            {cancelError && (
              <p role="alert" className="text-xs font-semibold text-danger">
                {cancelError}
              </p>
            )}
            <div className="flex justify-end gap-2.5">
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={() => setCancellingAppt(null)}
              >
                Keep
              </Button>
              <Button
                type="submit"
                variant="danger"
                size="sm"
                loading={cancelSubmitting}
              >
                Confirm Cancel
              </Button>
            </div>
          </form>
        )}
      </Modal>

      <Modal
        open={Boolean(reschedulingAppt)}
        onClose={() => setReschedulingAppt(null)}
        title="Reschedule Appointment"
        size="lg"
      >
        {reschedulingAppt && (
          <div className="space-y-4">
            <p className="text-sm text-muted">
              Select a new slot for{" "}
              <span className="font-bold text-navy">
                {reschedulingAppt.patientName}
              </span>{" "}
              with {reschedulingAppt.doctorName}.
            </p>

            <SlotPicker
              doctorId={reschedulingAppt.doctorId}
              patientId={reschedulingAppt.patientId}
              selectedDate={rescheduleDate}
              onDateChange={setRescheduleDate}
              selectedSlot={rescheduleSlot}
              onSelectSlot={setRescheduleSlot}
            />

            {rescheduleError && (
              <p role="alert" className="text-xs font-semibold text-danger">
                {rescheduleError}
              </p>
            )}

            <div className="flex justify-end gap-2.5 border-t border-blue-100 pt-4">
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={() => setReschedulingAppt(null)}
              >
                Cancel
              </Button>
              <Button
                type="button"
                variant="primary"
                size="sm"
                disabled={!rescheduleSlot}
                loading={rescheduleSubmitting}
                onClick={handleConfirmReschedule}
              >
                Confirm New Time
              </Button>
            </div>
          </div>
        )}
      </Modal>
    </div>
  );
}
