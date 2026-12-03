"use client";

import { useMemo, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { AlertTriangle, Pencil, Plus, Trash2 } from "lucide-react";
import Card from "@/components/ui/Card";
import Button from "@/components/ui/Button";
import Pill from "@/components/ui/Pill";
import Input from "@/components/ui/Input";
import Select from "@/components/ui/Select";
import Textarea from "@/components/ui/Textarea";
import Modal from "@/components/ui/Modal";
import StatusBadge from "@/components/ui/StatusBadge";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import { useToast } from "@/components/ui/Toast";
import {
  addDoctorDayOff,
  createDoctorSchedule,
  deleteDoctorDayOff,
  deleteDoctorSchedule,
  getDoctorDaysOff,
  getDoctorSchedules,
  updateDoctorSchedule,
} from "@/lib/api/schedules";
import {
  ensureTimeSeconds,
  formatDate,
  formatTime,
  formatTimeOnly,
  todayInClinic,
} from "@/lib/time";
import {
  applyApiFieldErrors,
  DAYS_OF_WEEK,
  dayOffSchema,
  scheduleSchema,
} from "@/lib/validators";

export default function DoctorScheduleManager({ doctorId }) {
  const queryClient = useQueryClient();
  const toast = useToast();

  const [scheduleModalOpen, setScheduleModalOpen] = useState(false);
  const [editingSchedule, setEditingSchedule] = useState(null);
  const [scheduleError, setScheduleError] = useState("");
  const [deletingScheduleId, setDeletingScheduleId] = useState(null);

  const [dayOffModalOpen, setDayOffModalOpen] = useState(false);
  const [dayOffError, setDayOffError] = useState("");
  const [affectedWarning, setAffectedWarning] = useState(null);
  const [deletingDayOffId, setDeletingDayOffId] = useState(null);

  const schedulesQuery = useQuery({
    queryKey: ["doctor-schedules", doctorId],
    queryFn: () => getDoctorSchedules(doctorId, { includeInactive: true }),
    enabled: Boolean(doctorId),
  });

  const daysOffQuery = useQuery({
    queryKey: ["doctor-days-off", doctorId],
    queryFn: () => getDoctorDaysOff(doctorId),
    enabled: Boolean(doctorId),
  });

  const scheduleForm = useForm({
    resolver: zodResolver(scheduleSchema),
    defaultValues: {
      dayOfWeek: "Monday",
      startTime: "09:00",
      endTime: "17:00",
      appointmentDuration: 30,
      isActive: true,
    },
  });

  const dayOffForm = useForm({
    resolver: zodResolver(dayOffSchema),
    defaultValues: {
      startDate: todayInClinic(),
      endDate: todayInClinic(),
      reason: "",
    },
  });

  const groupedSchedules = useMemo(() => {
    const map = new Map();
    for (const day of DAYS_OF_WEEK) {
      map.set(day, []);
    }
    for (const item of schedulesQuery.data || []) {
      const list = map.get(item.dayOfWeek) || [];
      list.push(item);
      map.set(item.dayOfWeek, list);
    }
    for (const [, list] of map) {
      list.sort((a, b) => a.startTime.localeCompare(b.startTime));
    }
    return map;
  }, [schedulesQuery.data]);

  const openAddSchedule = (dayOfWeek = "Monday") => {
    setEditingSchedule(null);
    setScheduleError("");
    scheduleForm.reset({
      dayOfWeek,
      startTime: "09:00",
      endTime: "17:00",
      appointmentDuration: 30,
      isActive: true,
    });
    setScheduleModalOpen(true);
  };

  const openEditSchedule = (item) => {
    setEditingSchedule(item);
    setScheduleError("");
    scheduleForm.reset({
      dayOfWeek: item.dayOfWeek,
      startTime: String(item.startTime).slice(0, 5),
      endTime: String(item.endTime).slice(0, 5),
      appointmentDuration: item.appointmentDuration,
      isActive: item.isActive,
    });
    setScheduleModalOpen(true);
  };

  const onSubmitSchedule = async (values) => {
    setScheduleError("");
    const payload = {
      dayOfWeek: values.dayOfWeek,
      startTime: ensureTimeSeconds(values.startTime),
      endTime: ensureTimeSeconds(values.endTime),
      appointmentDuration: Number(values.appointmentDuration),
      isActive: Boolean(values.isActive),
    };

    try {
      if (editingSchedule) {
        await updateDoctorSchedule(doctorId, editingSchedule.scheduleId, payload);
        toast.success("Working hours updated.");
      } else {
        await createDoctorSchedule(doctorId, payload);
        toast.success("Working hours added.");
      }
      setScheduleModalOpen(false);
      queryClient.invalidateQueries({ queryKey: ["doctor-schedules", doctorId] });
    } catch (err) {
      applyApiFieldErrors(err, scheduleForm.setError);
      setScheduleError(err?.message || "Unable to save schedule block.");
    }
  };

  const handleDeleteSchedule = async (scheduleId) => {
    setDeletingScheduleId(scheduleId);
    try {
      await deleteDoctorSchedule(doctorId, scheduleId);
      queryClient.invalidateQueries({ queryKey: ["doctor-schedules", doctorId] });
      toast.success("Schedule block deleted.");
    } catch (err) {
      toast.error(err?.message || "Unable to delete schedule block.");
    } finally {
      setDeletingScheduleId(null);
    }
  };

  const openAddDayOff = () => {
    setDayOffError("");
    const today = todayInClinic();
    dayOffForm.reset({
      startDate: today,
      endDate: today,
      reason: "",
    });
    setDayOffModalOpen(true);
  };

  const onSubmitDayOff = async (values) => {
    setDayOffError("");
    try {
      const created = await addDoctorDayOff(doctorId, {
        startDate: values.startDate,
        endDate: values.endDate,
        ...(values.reason ? { reason: values.reason } : {}),
      });
      setDayOffModalOpen(false);
      queryClient.invalidateQueries({ queryKey: ["doctor-days-off", doctorId] });
      toast.success("Day off recorded.");
      if (created?.affectedAppointments?.length > 0) {
        setAffectedWarning(created.affectedAppointments);
      } else {
        setAffectedWarning(null);
      }
    } catch (err) {
      applyApiFieldErrors(err, dayOffForm.setError);
      setDayOffError(err?.message || "Unable to add day off.");
    }
  };

  const handleDeleteDayOff = async (dayOffId) => {
    setDeletingDayOffId(dayOffId);
    try {
      await deleteDoctorDayOff(doctorId, dayOffId);
      queryClient.invalidateQueries({ queryKey: ["doctor-days-off", doctorId] });
      toast.success("Day off removed.");
    } catch (err) {
      toast.error(err?.message || "Unable to remove day off.");
    } finally {
      setDeletingDayOffId(null);
    }
  };

  const daysOff = daysOffQuery.data || [];

  return (
    <div className="space-y-8">
      {affectedWarning && affectedWarning.length > 0 && (
        <div
          role="alert"
          className="rounded-3xl border border-amber-300 bg-amber-50 p-5 shadow-sm"
        >
          <div className="flex items-start gap-3">
            <AlertTriangle
              className="mt-0.5 h-5 w-5 shrink-0 text-amber-700"
              aria-hidden="true"
            />
            <div className="flex-1 space-y-3">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <p className="text-sm font-bold text-amber-900">
                  These appointments are affected. Patients will be notified.
                </p>
                <button
                  type="button"
                  onClick={() => setAffectedWarning(null)}
                  className="text-xs font-semibold text-amber-800 hover:underline cursor-pointer"
                >
                  Dismiss
                </button>
              </div>
              <ul className="divide-y divide-amber-200 rounded-2xl bg-white/80 px-4 text-xs">
                {affectedWarning.map((appt) => (
                  <li
                    key={appt.appointmentId}
                    className="flex flex-wrap items-center justify-between gap-2 py-2.5"
                  >
                    <div>
                      <span className="font-bold text-navy">
                        {appt.patientName}
                      </span>
                      <span className="ml-2 text-muted">
                        {formatDate(appt.startTimeUtc)} ·{" "}
                        {formatTime(appt.startTimeUtc)}
                      </span>
                    </div>
                    <StatusBadge status={appt.status} />
                  </li>
                ))}
              </ul>
            </div>
          </div>
        </div>
      )}

      <section className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h2 className="text-xl font-bold text-navy">
              Weekly Working Hours
            </h2>
            <p className="text-sm text-muted">
              Recurring clinic hours and appointment slot lengths (5–240 min).
            </p>
          </div>
          <Button
            type="button"
            variant="primary"
            size="sm"
            onClick={() => openAddSchedule("Monday")}
          >
            <span className="inline-flex items-center gap-1.5">
              <Plus className="h-4 w-4" aria-hidden="true" />
              <span>Add Schedule Block</span>
            </span>
          </Button>
        </div>

        {schedulesQuery.isLoading ? (
          <div className="space-y-3">
            <Skeleton className="h-24 rounded-2xl" />
            <Skeleton className="h-24 rounded-2xl" />
          </div>
        ) : schedulesQuery.isError ? (
          <ErrorState
            title="Could not load schedules"
            message={schedulesQuery.error?.message}
            onRetry={() => schedulesQuery.refetch()}
          />
        ) : (
          <div className="grid gap-3">
            {DAYS_OF_WEEK.map((day) => {
              const blocks = groupedSchedules.get(day) || [];
              return (
                <Card key={day} padding="sm" className="rounded-2xl">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <h3 className="text-sm font-bold text-navy">{day}</h3>
                    <button
                      type="button"
                      onClick={() => openAddSchedule(day)}
                      className="text-xs font-semibold text-primary hover:underline cursor-pointer"
                    >
                      + Add block
                    </button>
                  </div>

                  {blocks.length === 0 ? (
                    <p className="mt-2 text-xs text-muted">
                      No working hours configured.
                    </p>
                  ) : (
                    <div className="mt-2.5 flex flex-wrap gap-2.5">
                      {blocks.map((block) => (
                        <div
                          key={block.scheduleId}
                          className={`flex items-center gap-3 rounded-2xl border px-3.5 py-2 text-xs ${
                            block.isActive
                              ? "border-blue-100 bg-sky-50/70 text-navy"
                              : "border-slate-200 bg-slate-50 text-muted"
                          }`}
                        >
                          <div>
                            <span className="font-bold">
                              {formatTimeOnly(block.startTime)} –{" "}
                              {formatTimeOnly(block.endTime)}
                            </span>
                            <span className="ml-2 text-muted">
                              ({block.appointmentDuration}m)
                            </span>
                            {!block.isActive && (
                              <span className="ml-2 rounded-full bg-slate-200 px-2 py-0.5 text-[10px] font-semibold">
                                Inactive
                              </span>
                            )}
                          </div>
                          <div className="flex items-center gap-1">
                            <button
                              type="button"
                              onClick={() => openEditSchedule(block)}
                              aria-label={`Edit ${day} schedule`}
                              className="rounded-full p-1 text-navy hover:bg-white cursor-pointer"
                            >
                              <Pencil className="h-3.5 w-3.5" aria-hidden="true" />
                            </button>
                            <button
                              type="button"
                              disabled={deletingScheduleId === block.scheduleId}
                              onClick={() =>
                                handleDeleteSchedule(block.scheduleId)
                              }
                              aria-label={`Delete ${day} schedule`}
                              className="rounded-full p-1 text-danger hover:bg-red-50 disabled:opacity-50 cursor-pointer"
                            >
                              <Trash2 className="h-3.5 w-3.5" aria-hidden="true" />
                            </button>
                          </div>
                        </div>
                      ))}
                    </div>
                  )}
                </Card>
              );
            })}
          </div>
        )}
      </section>

      <section className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h2 className="text-xl font-bold text-navy">Days Off &amp; Leave</h2>
            <p className="text-sm text-muted">
              Block dates when the doctor is unavailable for appointments.
            </p>
          </div>
          <Button
            type="button"
            variant="secondary"
            size="sm"
            onClick={openAddDayOff}
          >
            <span className="inline-flex items-center gap-1.5">
              <Plus className="h-4 w-4" aria-hidden="true" />
              <span>Add Day Off</span>
            </span>
          </Button>
        </div>

        {daysOffQuery.isLoading ? (
          <Skeleton className="h-28 rounded-2xl" />
        ) : daysOffQuery.isError ? (
          <ErrorState
            title="Could not load days off"
            message={daysOffQuery.error?.message}
            onRetry={() => daysOffQuery.refetch()}
          />
        ) : daysOff.length === 0 ? (
          <EmptyState
            title="No days off scheduled"
            description="Add a single day or date range when unavailable."
          />
        ) : (
          <div className="grid gap-3 sm:grid-cols-2">
            {daysOff.map((dayOff) => (
              <Card
                key={dayOff.dayOffId}
                padding="sm"
                className="flex items-start justify-between gap-3 rounded-2xl"
              >
                <div className="space-y-1">
                  <Pill variant="soft">
                    {formatDate(dayOff.startDate)}
                    {dayOff.endDate !== dayOff.startDate
                      ? ` – ${formatDate(dayOff.endDate)}`
                      : ""}
                  </Pill>
                  <p className="text-sm font-medium text-navy">
                    {dayOff.reason || "No reason specified"}
                  </p>
                </div>
                <button
                  type="button"
                  disabled={deletingDayOffId === dayOff.dayOffId}
                  onClick={() => handleDeleteDayOff(dayOff.dayOffId)}
                  aria-label="Delete day off"
                  className="rounded-full p-1.5 text-danger hover:bg-red-50 disabled:opacity-50 cursor-pointer"
                >
                  <Trash2 className="h-4 w-4" aria-hidden="true" />
                </button>
              </Card>
            ))}
          </div>
        )}
      </section>

      <Modal
        open={scheduleModalOpen}
        onClose={() => setScheduleModalOpen(false)}
        title={editingSchedule ? "Edit Schedule Block" : "Add Schedule Block"}
      >
        <form
          onSubmit={scheduleForm.handleSubmit(onSubmitSchedule)}
          noValidate
          className="space-y-4"
        >
          {scheduleError && (
            <div
              role="alert"
              className="rounded-xl border border-red-200 bg-red-50 px-3.5 py-2.5 text-xs font-semibold text-danger"
            >
              {scheduleError}
            </div>
          )}

          <Select
            label="Day of Week"
            error={scheduleForm.formState.errors.dayOfWeek?.message}
            required
            {...scheduleForm.register("dayOfWeek")}
          >
            {DAYS_OF_WEEK.map((d) => (
              <option key={d} value={d}>
                {d}
              </option>
            ))}
          </Select>

          <div className="grid gap-3 sm:grid-cols-2">
            <Input
              label="Start Time"
              type="time"
              error={scheduleForm.formState.errors.startTime?.message}
              required
              {...scheduleForm.register("startTime")}
            />
            <Input
              label="End Time"
              type="time"
              error={scheduleForm.formState.errors.endTime?.message}
              required
              {...scheduleForm.register("endTime")}
            />
          </div>

          <Input
            label="Appointment Duration (minutes)"
            type="number"
            min={5}
            max={240}
            error={scheduleForm.formState.errors.appointmentDuration?.message}
            required
            {...scheduleForm.register("appointmentDuration")}
          />

          <label className="flex items-center gap-2 text-sm font-medium text-navy cursor-pointer">
            <input
              type="checkbox"
              className="h-4 w-4 rounded border-blue-200 text-primary"
              {...scheduleForm.register("isActive")}
            />
            <span>Active schedule block</span>
          </label>

          <div className="flex justify-end gap-2.5 pt-2">
            <Button
              type="button"
              variant="ghost"
              size="sm"
              onClick={() => setScheduleModalOpen(false)}
            >
              Cancel
            </Button>
            <Button
              type="submit"
              variant="primary"
              size="sm"
              loading={scheduleForm.formState.isSubmitting}
            >
              {editingSchedule ? "Save Changes" : "Add Block"}
            </Button>
          </div>
        </form>
      </Modal>

      <Modal
        open={dayOffModalOpen}
        onClose={() => setDayOffModalOpen(false)}
        title="Add Day Off"
      >
        <form
          onSubmit={dayOffForm.handleSubmit(onSubmitDayOff)}
          noValidate
          className="space-y-4"
        >
          {dayOffError && (
            <div
              role="alert"
              className="rounded-xl border border-red-200 bg-red-50 px-3.5 py-2.5 text-xs font-semibold text-danger"
            >
              {dayOffError}
            </div>
          )}

          <div className="grid gap-3 sm:grid-cols-2">
            <Input
              label="Start Date"
              type="date"
              error={dayOffForm.formState.errors.startDate?.message}
              required
              {...dayOffForm.register("startDate")}
            />
            <Input
              label="End Date"
              type="date"
              error={dayOffForm.formState.errors.endDate?.message}
              required
              {...dayOffForm.register("endDate")}
            />
          </div>

          <Textarea
            label="Reason (Optional)"
            placeholder="Conference, annual leave, clinic training..."
            maxLength={250}
            error={dayOffForm.formState.errors.reason?.message}
            {...dayOffForm.register("reason")}
          />

          <div className="flex justify-end gap-2.5 pt-2">
            <Button
              type="button"
              variant="ghost"
              size="sm"
              onClick={() => setDayOffModalOpen(false)}
            >
              Cancel
            </Button>
            <Button
              type="submit"
              variant="primary"
              size="sm"
              loading={dayOffForm.formState.isSubmitting}
            >
              Save Day Off
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
