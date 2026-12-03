"use client";

import { useMemo, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import Card from "@/components/ui/Card";
import Button from "@/components/ui/Button";
import StatusBadge from "@/components/ui/StatusBadge";
import Modal from "@/components/ui/Modal";
import Textarea from "@/components/ui/Textarea";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import SlotPicker from "@/components/booking/SlotPicker";
import { useToast } from "@/components/ui/Toast";
import { canPatientModifyAppointment } from "@/lib/bookingRules";
import {
  cancelAppointment,
  getAppointments,
  rescheduleAppointment,
} from "@/lib/api/appointments";
import {
  formatDate,
  formatTime,
  parseUtc,
  todayInClinic,
} from "@/lib/time";

const TABS = [
  { id: "upcoming", label: "Upcoming" },
  { id: "past", label: "Past" },
  { id: "cancelled", label: "Cancelled" },
];

export default function PatientAppointmentsPage() {
  const queryClient = useQueryClient();
  const toast = useToast();
  const [mountTime] = useState(() => Date.now());
  const [activeTab, setActiveTab] = useState("upcoming");

  const [cancellingAppt, setCancellingAppt] = useState(null);
  const [cancelReason, setCancelReason] = useState("");
  const [cancelError, setCancelError] = useState("");
  const [cancelSubmitting, setCancelSubmitting] = useState(false);

  const [reschedulingAppt, setReschedulingAppt] = useState(null);
  const [rescheduleDate, setRescheduleDate] = useState(() => todayInClinic());
  const [rescheduleSlot, setRescheduleSlot] = useState(null);
  const [rescheduleError, setRescheduleError] = useState("");
  const [rescheduleSubmitting, setRescheduleSubmitting] = useState(false);

  const appointmentsQuery = useQuery({
    queryKey: ["appointments", "patient-list"],
    queryFn: () => getAppointments(),
  });

  const referenceNow = appointmentsQuery.dataUpdatedAt || mountTime;

  const grouped = useMemo(() => {
    const items = appointmentsQuery.data || [];
    const upcoming = [];
    const past = [];
    const cancelled = [];

    for (const appt of items) {
      const startMs = parseUtc(appt.startTimeUtc)?.getTime() || 0;
      if (appt.status === "Cancelled") {
        cancelled.push(appt);
      } else if (
        (appt.status === "Confirmed" || appt.status === "CheckedIn") &&
        startMs > referenceNow
      ) {
        upcoming.push(appt);
      } else {
        past.push(appt);
      }
    }

    upcoming.sort(
      (a, b) =>
        (parseUtc(a.startTimeUtc)?.getTime() || 0) -
        (parseUtc(b.startTimeUtc)?.getTime() || 0)
    );
    past.sort(
      (a, b) =>
        (parseUtc(b.startTimeUtc)?.getTime() || 0) -
        (parseUtc(a.startTimeUtc)?.getTime() || 0)
    );
    cancelled.sort(
      (a, b) =>
        (parseUtc(b.startTimeUtc)?.getTime() || 0) -
        (parseUtc(a.startTimeUtc)?.getTime() || 0)
    );

    return { upcoming, past, cancelled };
  }, [appointmentsQuery.data, referenceNow]);

  const displayedList = grouped[activeTab] || [];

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
      setCancelError(err?.message || "Unable to cancel this appointment.");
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
      toast.success("Appointment rescheduled successfully.");
    } catch (err) {
      setRescheduleError(
        err?.message || "Unable to reschedule this appointment."
      );
    } finally {
      setRescheduleSubmitting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
            My Appointments
          </h1>
          <p className="mt-1 text-sm text-muted">
            View, reschedule, or cancel appointments for yourself and your
            dependents.
          </p>
        </div>
        <Button href="/patient/book" variant="primary" size="md" rightArrow>
          Book Appointment
        </Button>
      </div>

      <div className="flex flex-wrap gap-2">
        {TABS.map((tab) => {
          const count = grouped[tab.id]?.length || 0;
          const active = activeTab === tab.id;
          return (
            <button
              key={tab.id}
              type="button"
              onClick={() => setActiveTab(tab.id)}
              className={`inline-flex items-center gap-2 rounded-full px-4 py-2 text-sm font-semibold transition-colors cursor-pointer ${
                active
                  ? "bg-primary text-white shadow-xs"
                  : "bg-white text-navy border border-blue-100 hover:bg-sky-50"
              }`}
            >
              <span>{tab.label}</span>
              <span
                className={`rounded-full px-2 py-0.5 text-xs ${
                  active
                    ? "bg-white/20 text-white"
                    : "bg-sky-100 text-primary"
                }`}
              >
                {count}
              </span>
            </button>
          );
        })}
      </div>

      {appointmentsQuery.isLoading ? (
        <div className="space-y-3">
          {Array.from({ length: 3 }).map((_, idx) => (
            <Skeleton key={idx} className="h-28 w-full rounded-2xl" />
          ))}
        </div>
      ) : appointmentsQuery.isError ? (
        <ErrorState
          title="Could not load appointments"
          message={appointmentsQuery.error?.message}
          onRetry={() => appointmentsQuery.refetch()}
        />
      ) : displayedList.length === 0 ? (
        <EmptyState
          title={`No ${activeTab} appointments`}
          description="Appointments matching this category will appear here."
        />
      ) : (
        <div className="space-y-4">
          {displayedList.map((appt) => {
            const isConfirmed = appt.status === "Confirmed";
            const modifyCheck = canPatientModifyAppointment(appt, referenceNow);
            const insideCutoff = modifyCheck.insideCutoff;

            return (
              <Card key={appt.appointmentId} padding="md" className="rounded-3xl">
                <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-start">
                  <div className="space-y-1.5">
                    <div className="flex flex-wrap items-center gap-2.5">
                      <StatusBadge status={appt.status} />
                      <span className="text-xs font-medium text-muted">
                        Patient: {appt.patientName}
                      </span>
                    </div>
                    <h2 className="text-lg font-bold text-navy">
                      {appt.doctorName}
                    </h2>
                    <p className="text-sm font-semibold text-primary">
                      {appt.specialtyName}
                    </p>
                    <p className="text-sm font-medium text-navy">
                      {formatDate(appt.startTimeUtc)} ·{" "}
                      {formatTime(appt.startTimeUtc)} –{" "}
                      {formatTime(appt.endTimeUtc)}
                    </p>
                    {appt.visitReason && (
                      <p className="text-xs text-muted">
                        Reason: {appt.visitReason}
                      </p>
                    )}
                    {appt.cancellationReason && (
                      <p className="text-xs font-medium text-danger">
                        Cancellation reason: {appt.cancellationReason}
                      </p>
                    )}
                  </div>

                  {isConfirmed && (
                    <div className="flex flex-col items-start gap-2 sm:items-end">
                      <div className="flex flex-wrap gap-2">
                        <Button
                          type="button"
                          variant="secondary"
                          size="sm"
                          disabled={insideCutoff}
                          onClick={() => {
                            setRescheduleError("");
                            setRescheduleDate(todayInClinic());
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
                          disabled={insideCutoff}
                          onClick={() => {
                            setCancelError("");
                            setCancelReason("");
                            setCancellingAppt(appt);
                          }}
                        >
                          Cancel
                        </Button>
                      </div>
                      {insideCutoff && (
                        <p className="max-w-xs text-xs font-medium text-amber-700 sm:text-right">
                          Less than 2 hours left. Please contact the reception
                          desk.
                        </p>
                      )}
                    </div>
                  )}
                </div>
              </Card>
            );
          })}
        </div>
      )}

      <Modal
        open={Boolean(cancellingAppt)}
        onClose={() => setCancellingAppt(null)}
        title="Cancel Appointment"
      >
        {cancellingAppt && (
          <form onSubmit={handleConfirmCancel} className="space-y-4">
            <p className="text-sm text-muted">
              Are you sure you want to cancel your visit with{" "}
              <span className="font-bold text-navy">
                {cancellingAppt.doctorName}
              </span>{" "}
              on {formatDate(cancellingAppt.startTimeUtc)} at{" "}
              {formatTime(cancellingAppt.startTimeUtc)}?
            </p>

            <Textarea
              label="Reason for cancellation (Optional)"
              placeholder="Let the clinic know why you are cancelling"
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
                Keep Appointment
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
              Choose a new date and time with{" "}
              <span className="font-bold text-navy">
                {reschedulingAppt.doctorName}
              </span>
              .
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
