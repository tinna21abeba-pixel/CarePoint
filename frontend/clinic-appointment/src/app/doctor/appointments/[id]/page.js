"use client";

import { useState } from "react";
import { useParams } from "next/navigation";
import Link from "next/link";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { ArrowLeft } from "lucide-react";
import Card from "@/components/ui/Card";
import Button from "@/components/ui/Button";
import StatusBadge from "@/components/ui/StatusBadge";
import Modal from "@/components/ui/Modal";
import Textarea from "@/components/ui/Textarea";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import { useToast } from "@/components/ui/Toast";
import {
  cancelAppointment,
  completeAppointment,
  getAppointmentById,
  markAppointmentNoShow,
} from "@/lib/api/appointments";
import { getPatientById, getPatientVisitHistory } from "@/lib/api/patients";
import {
  createVisitNote,
  getVisitNoteByAppointmentId,
  updateVisitNote,
} from "@/lib/api/visitNotes";
import { formatDate, formatDateTime, formatTime } from "@/lib/time";
import { applyApiFieldErrors, visitNoteSchema } from "@/lib/validators";

export default function DoctorAppointmentDetailPage() {
  const params = useParams();
  const appointmentId = typeof params?.id === "string" ? params.id : "";
  const queryClient = useQueryClient();
  const toast = useToast();

  const [actionError, setActionError] = useState("");
  const [actionBusy, setActionBusy] = useState(false);

  const [cancelOpen, setCancelOpen] = useState(false);
  const [cancelReason, setCancelReason] = useState("");
  const [cancelError, setCancelError] = useState("");

  const [noteError, setNoteError] = useState("");

  const appointmentQuery = useQuery({
    queryKey: ["appointments", "detail", appointmentId],
    queryFn: () => getAppointmentById(appointmentId),
    enabled: Boolean(appointmentId),
  });

  const appointment = appointmentQuery.data;
  const patientId = appointment?.patientId || "";

  const patientQuery = useQuery({
    queryKey: ["patients", "detail", patientId],
    queryFn: () => getPatientById(patientId),
    enabled: Boolean(patientId),
  });

  const historyQuery = useQuery({
    queryKey: ["patients", "visit-history", patientId],
    queryFn: () => getPatientVisitHistory(patientId),
    enabled: Boolean(patientId),
  });

  const isCompleted = appointment?.status === "Completed";

  const visitNoteQuery = useQuery({
    queryKey: ["visit-notes", "by-appointment", appointmentId],
    queryFn: async () => {
      try {
        return await getVisitNoteByAppointmentId(appointmentId);
      } catch (err) {
        if (err?.status === 404) return null;
        throw err;
      }
    },
    enabled: Boolean(appointmentId && isCompleted),
    retry: false,
  });

  const existingNote = visitNoteQuery.data;

  const noteForm = useForm({
    resolver: zodResolver(visitNoteSchema),
    values: {
      note: existingNote?.note || "",
    },
  });

  const invalidateAppointmentData = () => {
    queryClient.invalidateQueries({
      queryKey: ["appointments", "detail", appointmentId],
    });
    queryClient.invalidateQueries({ queryKey: ["doctor-agenda"] });
    queryClient.invalidateQueries({ queryKey: ["appointments"] });
  };

  const handleMarkNoShow = async () => {
    setActionError("");
    setActionBusy(true);
    try {
      await markAppointmentNoShow(appointmentId);
      invalidateAppointmentData();
      toast.success("Appointment marked as No-show.");
    } catch (err) {
      setActionError(err?.message || "Could not mark as No-show.");
    } finally {
      setActionBusy(false);
    }
  };

  const handleComplete = async () => {
    setActionError("");
    setActionBusy(true);
    try {
      await completeAppointment(appointmentId);
      invalidateAppointmentData();
      toast.success("Appointment marked as Completed.");
    } catch (err) {
      setActionError(err?.message || "Could not complete appointment.");
    } finally {
      setActionBusy(false);
    }
  };

  const handleCancelSubmit = async (e) => {
    e.preventDefault();
    const trimmed = cancelReason.trim();
    if (!trimmed) {
      setCancelError("A cancellation reason is required for doctors.");
      return;
    }

    setCancelError("");
    setActionBusy(true);
    try {
      await cancelAppointment(appointmentId, {
        cancellationReason: trimmed,
      });
      setCancelOpen(false);
      setCancelReason("");
      invalidateAppointmentData();
      toast.success("Appointment cancelled.");
    } catch (err) {
      setCancelError(err?.message || "Unable to cancel appointment.");
    } finally {
      setActionBusy(false);
    }
  };

  const handleSaveNote = async (values) => {
    setNoteError("");
    try {
      if (existingNote) {
        await updateVisitNote(existingNote.visitNoteId, { note: values.note });
        toast.success("Visit note updated.");
      } else {
        await createVisitNote({ appointmentId, note: values.note });
        toast.success("Visit note saved.");
      }
      queryClient.invalidateQueries({
        queryKey: ["visit-notes", "by-appointment", appointmentId],
      });
      if (patientId) {
        queryClient.invalidateQueries({
          queryKey: ["patients", "visit-history", patientId],
        });
      }
    } catch (err) {
      applyApiFieldErrors(err, noteForm.setError);
      setNoteError(err?.message || "Unable to save visit note.");
    }
  };

  const patient = patientQuery.data;
  const history = historyQuery.data || [];

  return (
    <div className="space-y-6">
      <Link
        href="/doctor"
        className="inline-flex items-center gap-1.5 text-sm font-semibold text-primary hover:text-bright"
      >
        <ArrowLeft className="h-4 w-4" aria-hidden="true" />
        <span>Back to agenda</span>
      </Link>

      {appointmentQuery.isLoading ? (
        <Skeleton className="h-48 rounded-3xl" />
      ) : appointmentQuery.isError || !appointment ? (
        <ErrorState
          title="Could not load appointment"
          message={appointmentQuery.error?.message}
          onRetry={() => appointmentQuery.refetch()}
        />
      ) : (
        <>
          <Card padding="lg" className="rounded-3xl">
            <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-start">
              <div className="space-y-2">
                <StatusBadge status={appointment.status} />
                <h1 className="text-2xl font-extrabold text-navy">
                  {appointment.patientName}
                </h1>
                <p className="text-sm font-semibold text-primary">
                  {formatDate(appointment.startTimeUtc)} ·{" "}
                  {formatTime(appointment.startTimeUtc)} –{" "}
                  {formatTime(appointment.endTimeUtc)}
                </p>
                {appointment.visitReason && (
                  <p className="text-sm text-muted">
                    <span className="font-semibold text-navy">Reason:</span>{" "}
                    {appointment.visitReason}
                  </p>
                )}
                {appointment.cancellationReason && (
                  <p className="text-sm font-medium text-danger">
                    Cancellation reason: {appointment.cancellationReason}
                  </p>
                )}
              </div>

              {appointment.status === "Confirmed" && (
                <div className="flex flex-wrap gap-2">
                  <Button
                    type="button"
                    variant="secondary"
                    size="sm"
                    loading={actionBusy}
                    onClick={handleMarkNoShow}
                  >
                    Mark no-show
                  </Button>
                  <Button
                    type="button"
                    variant="danger"
                    size="sm"
                    disabled={actionBusy}
                    onClick={() => {
                      setCancelError("");
                      setCancelReason("");
                      setCancelOpen(true);
                    }}
                  >
                    Cancel
                  </Button>
                </div>
              )}

              {appointment.status === "CheckedIn" && (
                <Button
                  type="button"
                  variant="primary"
                  size="md"
                  loading={actionBusy}
                  onClick={handleComplete}
                >
                  Mark completed
                </Button>
              )}
            </div>

            {actionError && (
              <p role="alert" className="mt-4 text-xs font-semibold text-danger">
                {actionError}
              </p>
            )}
          </Card>

          {isCompleted && (
            <Card padding="lg" className="rounded-3xl">
              <h2 className="text-lg font-bold text-navy">Visit Note</h2>
              <p className="mt-0.5 text-sm text-muted">
                Private clinical note visible only to you and the patient.
              </p>

              {visitNoteQuery.isLoading ? (
                <Skeleton className="mt-4 h-32 rounded-2xl" />
              ) : visitNoteQuery.isError ? (
                <div className="mt-4">
                  <ErrorState
                    title="Could not load visit note"
                    message={visitNoteQuery.error?.message}
                    onRetry={() => visitNoteQuery.refetch()}
                  />
                </div>
              ) : (
                <form
                  onSubmit={noteForm.handleSubmit(handleSaveNote)}
                  noValidate
                  className="mt-4 space-y-4"
                >
                  {noteError && (
                    <p role="alert" className="text-xs font-semibold text-danger">
                      {noteError}
                    </p>
                  )}

                  <Textarea
                    label="Clinical Note"
                    rows={5}
                    maxLength={4000}
                    placeholder="Record diagnosis, findings, and follow-up guidance..."
                    error={noteForm.formState.errors.note?.message}
                    required
                    {...noteForm.register("note")}
                  />

                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <span className="text-xs text-muted">
                      {existingNote
                        ? `Last updated ${formatDateTime(existingNote.updatedAt || existingNote.createdAt)}`
                        : "No visit note recorded yet"}
                    </span>
                    <Button
                      type="submit"
                      variant="primary"
                      size="sm"
                      loading={noteForm.formState.isSubmitting}
                    >
                      {existingNote ? "Update Visit Note" : "Save Visit Note"}
                    </Button>
                  </div>
                </form>
              )}
            </Card>
          )}

          <div className="grid gap-6 lg:grid-cols-12">
            <Card padding="md" className="rounded-3xl lg:col-span-5">
              <h2 className="text-lg font-bold text-navy">Patient Profile</h2>
              {patientQuery.isLoading ? (
                <Skeleton className="mt-4 h-32 rounded-2xl" />
              ) : patientQuery.isError || !patient ? (
                <p className="mt-3 text-sm text-muted">
                  Patient profile unavailable.
                </p>
              ) : (
                <dl className="mt-4 space-y-2.5 text-sm">
                  <div className="flex justify-between gap-2">
                    <dt className="text-muted">Full Name</dt>
                    <dd className="font-bold text-navy">{patient.fullName}</dd>
                  </div>
                  <div className="flex justify-between gap-2">
                    <dt className="text-muted">Phone</dt>
                    <dd className="font-medium text-navy">
                      {patient.phoneNumber || "Not set"}
                    </dd>
                  </div>
                  <div className="flex justify-between gap-2">
                    <dt className="text-muted">Email</dt>
                    <dd className="font-medium text-navy">
                      {patient.email || "Walk-in / No email"}
                    </dd>
                  </div>
                  <div className="flex justify-between gap-2">
                    <dt className="text-muted">Date of Birth</dt>
                    <dd className="font-medium text-navy">
                      {patient.dateOfBirth
                        ? formatDate(patient.dateOfBirth)
                        : "Not set"}
                    </dd>
                  </div>
                  <div className="flex justify-between gap-2">
                    <dt className="text-muted">Gender</dt>
                    <dd className="font-medium text-navy">
                      {patient.gender || "Not set"}
                    </dd>
                  </div>
                </dl>
              )}
            </Card>

            <Card padding="md" className="rounded-3xl lg:col-span-7">
              <h2 className="text-lg font-bold text-navy">
                Patient Visit History
              </h2>
              {historyQuery.isLoading ? (
                <Skeleton className="mt-4 h-32 rounded-2xl" />
              ) : historyQuery.isError ? (
                <ErrorState
                  title="Could not load visit history"
                  message={historyQuery.error?.message}
                  onRetry={() => historyQuery.refetch()}
                />
              ) : history.length === 0 ? (
                <div className="mt-4">
                  <EmptyState
                    title="No prior visits"
                    description="Previous appointments with this patient will appear here."
                  />
                </div>
              ) : (
                <ul className="mt-4 divide-y divide-blue-50">
                  {history.map((item) => (
                    <li
                      key={item.appointmentId}
                      className="space-y-1.5 py-3 text-sm"
                    >
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div>
                          <p className="font-bold text-navy">
                            {item.doctorName} ·{" "}
                            <span className="text-primary">
                              {item.specialtyName}
                            </span>
                          </p>
                          <p className="text-xs text-muted">
                            {formatDate(item.startTimeUtc)} at{" "}
                            {formatTime(item.startTimeUtc)}
                          </p>
                        </div>
                        <StatusBadge status={item.status} />
                      </div>
                      {item.visitReason && (
                        <p className="text-xs text-muted">
                          Reason: {item.visitReason}
                        </p>
                      )}
                      {item.visitSummary && (
                        <p className="rounded-xl bg-sky-50/70 p-2.5 text-xs text-navy">
                          {item.visitSummary}
                        </p>
                      )}
                    </li>
                  ))}
                </ul>
              )}
            </Card>
          </div>
        </>
      )}

      <Modal
        open={cancelOpen}
        onClose={() => setCancelOpen(false)}
        title="Cancel Appointment"
      >
        <form onSubmit={handleCancelSubmit} className="space-y-4">
          <p className="text-sm text-muted">
            Please provide a cancellation reason. The patient will be notified.
          </p>
          <Textarea
            label="Cancellation Reason"
            placeholder="Explain why this appointment is being cancelled..."
            maxLength={500}
            value={cancelReason}
            onChange={(e) => setCancelReason(e.target.value)}
            required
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
              onClick={() => setCancelOpen(false)}
            >
              Back
            </Button>
            <Button
              type="submit"
              variant="danger"
              size="sm"
              loading={actionBusy}
            >
              Confirm Cancel
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
