"use client";

import { useMemo, useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { CalendarOff, ChevronLeft, ChevronRight, Clock } from "lucide-react";
import Card from "@/components/ui/Card";
import Button from "@/components/ui/Button";
import StatusBadge from "@/components/ui/StatusBadge";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import { getMyDailyAgenda, getMyWeeklyAgenda } from "@/lib/api/schedules";
import {
  addDays,
  formatDate,
  formatTime,
  mondayOfWeek,
  parseUtc,
  todayInClinic,
} from "@/lib/time";

export default function DoctorAgendaPage() {
  const [today] = useState(() => todayInClinic());
  const [weekStart, setWeekStart] = useState(() => mondayOfWeek(todayInClinic()));
  const [mountTime] = useState(() => Date.now());

  const dailyQuery = useQuery({
    queryKey: ["doctor-agenda", "daily", today],
    queryFn: () => getMyDailyAgenda({ date: today }),
  });

  const weeklyQuery = useQuery({
    queryKey: ["doctor-agenda", "weekly", weekStart],
    queryFn: () => getMyWeeklyAgenda({ weekStartDate: weekStart }),
  });

  const daily = dailyQuery.data;
  const weekly = weeklyQuery.data;
  const referenceNow = dailyQuery.dataUpdatedAt || mountTime;

  const { sortedDailyAppointments, nextPatientAppointment } = useMemo(() => {
    const list = [...(daily?.appointments || [])].sort(
      (a, b) =>
        (parseUtc(a.startTimeUtc)?.getTime() || 0) -
        (parseUtc(b.startTimeUtc)?.getTime() || 0)
    );

    const nextActive =
      list.find((appt) => appt.status === "CheckedIn") ||
      list.find(
        (appt) =>
          appt.status === "Confirmed" &&
          (parseUtc(appt.endTimeUtc)?.getTime() || 0) >= referenceNow
      ) ||
      null;

    return {
      sortedDailyAppointments: list,
      nextPatientAppointment: nextActive,
    };
  }, [daily, referenceNow]);

  return (
    <div className="space-y-8">
      <div>
        <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
          Doctor Agenda
        </h1>
        <p className="mt-1 text-sm text-muted">
          Today&apos;s clinic schedule ({formatDate(today)}) and weekly view.
        </p>
      </div>

      <section className="space-y-4">
        {dailyQuery.isLoading ? (
          <div className="space-y-3">
            <Skeleton className="h-32 rounded-3xl" />
            <Skeleton className="h-44 rounded-3xl" />
          </div>
        ) : dailyQuery.isError ? (
          <ErrorState
            title="Could not load today's agenda"
            message={dailyQuery.error?.message}
            onRetry={() => dailyQuery.refetch()}
          />
        ) : (
          <>
            {daily?.isDayOff && (
              <div
                role="status"
                className="flex items-center gap-3 rounded-2xl border border-amber-300 bg-amber-50 px-5 py-4 text-sm text-amber-900"
              >
                <CalendarOff className="h-5 w-5 shrink-0" aria-hidden="true" />
                <div>
                  <p className="font-bold">Day off</p>
                  {daily.dayOffReason && (
                    <p className="text-xs">{daily.dayOffReason}</p>
                  )}
                </div>
              </div>
            )}

            {nextPatientAppointment && (
              <div className="rounded-3xl border border-blue-200 bg-gradient-to-br from-white via-sky-50/80 to-sky-100/80 p-6 shadow-card">
                <div className="flex flex-wrap items-center justify-between gap-4">
                  <div className="space-y-1.5">
                    <p className="text-xs font-bold uppercase tracking-wider text-primary">
                      Next Upcoming Patient
                    </p>
                    <h2 className="text-xl font-extrabold text-navy">
                      {nextPatientAppointment.patientName}
                    </h2>
                    <p className="flex items-center gap-1.5 text-sm font-semibold text-muted">
                      <Clock className="h-4 w-4 text-primary" aria-hidden="true" />
                      <span>
                        {formatTime(nextPatientAppointment.startTimeUtc)} –{" "}
                        {formatTime(nextPatientAppointment.endTimeUtc)}
                      </span>
                    </p>
                    {nextPatientAppointment.visitReason && (
                      <p className="text-xs text-muted">
                        Reason: {nextPatientAppointment.visitReason}
                      </p>
                    )}
                  </div>
                  <div className="flex flex-col items-start gap-2.5 sm:items-end">
                    <StatusBadge status={nextPatientAppointment.status} />
                    <Button
                      href={`/doctor/appointments/${nextPatientAppointment.appointmentId}`}
                      variant="primary"
                      size="sm"
                      rightArrow
                    >
                      Open Visit
                    </Button>
                  </div>
                </div>
              </div>
            )}

            <Card padding="md" className="rounded-3xl">
              <div className="flex items-center justify-between gap-2">
                <h2 className="text-lg font-bold text-navy">
                  Today&apos;s Appointments
                </h2>
                <span className="text-xs font-semibold text-muted">
                  {sortedDailyAppointments.length} scheduled
                </span>
              </div>

              {sortedDailyAppointments.length === 0 ? (
                <div className="mt-4">
                  <EmptyState
                    title="No appointments today"
                    description="Scheduled patient visits for today will appear here."
                  />
                </div>
              ) : (
                <ul className="mt-4 divide-y divide-blue-50">
                  {sortedDailyAppointments.map((appt) => (
                    <li
                      key={appt.appointmentId}
                      className="flex flex-col justify-between gap-3 py-3.5 sm:flex-row sm:items-center"
                    >
                      <div className="space-y-1">
                        <div className="flex flex-wrap items-center gap-2.5">
                          <span className="text-sm font-extrabold text-primary">
                            {formatTime(appt.startTimeUtc)} –{" "}
                            {formatTime(appt.endTimeUtc)}
                          </span>
                          <StatusBadge status={appt.status} />
                        </div>
                        <p className="text-base font-bold text-navy">
                          {appt.patientName}
                        </p>
                        <p className="text-xs text-muted">
                          {appt.visitReason || "No reason provided"}
                        </p>
                      </div>

                      <Button
                        href={`/doctor/appointments/${appt.appointmentId}`}
                        variant="secondary"
                        size="sm"
                        rightArrow
                      >
                        Manage Visit
                      </Button>
                    </li>
                  ))}
                </ul>
              )}
            </Card>
          </>
        )}
      </section>

      <section className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h2 className="text-xl font-bold text-navy">Weekly Schedule</h2>
            {weekly && (
              <p className="text-sm text-muted">
                {formatDate(weekly.weekStartDate)} –{" "}
                {formatDate(weekly.weekEndDate)}
              </p>
            )}
          </div>
          <div className="flex items-center gap-2">
            <Button
              type="button"
              variant="secondary"
              size="sm"
              onClick={() => setWeekStart((w) => addDays(w, -7))}
            >
              <span className="inline-flex items-center gap-1">
                <ChevronLeft className="h-4 w-4" aria-hidden="true" />
                <span>Previous</span>
              </span>
            </Button>
            <Button
              type="button"
              variant="secondary"
              size="sm"
              onClick={() => setWeekStart(mondayOfWeek(today))}
            >
              This Week
            </Button>
            <Button
              type="button"
              variant="secondary"
              size="sm"
              onClick={() => setWeekStart((w) => addDays(w, 7))}
            >
              <span className="inline-flex items-center gap-1">
                <span>Next</span>
                <ChevronRight className="h-4 w-4" aria-hidden="true" />
              </span>
            </Button>
          </div>
        </div>

        {weeklyQuery.isLoading ? (
          <div className="grid grid-cols-1 gap-3 lg:grid-cols-7">
            {Array.from({ length: 7 }).map((_, idx) => (
              <Skeleton key={idx} className="h-48 rounded-2xl" />
            ))}
          </div>
        ) : weeklyQuery.isError ? (
          <ErrorState
            title="Could not load weekly agenda"
            message={weeklyQuery.error?.message}
            onRetry={() => weeklyQuery.refetch()}
          />
        ) : (
          <div className="grid grid-cols-1 gap-3 lg:grid-cols-7">
            {(weekly?.days || []).map((day) => {
              const isToday = day.date === today;
              return (
                <div
                  key={day.date}
                  className={`flex flex-col rounded-2xl border p-3 ${
                    isToday
                      ? "border-primary bg-sky-50/70 shadow-xs"
                      : "border-blue-100 bg-white/95 shadow-xs"
                  }`}
                >
                  <div className="border-b border-blue-50 pb-2">
                    <p className="text-xs font-bold uppercase tracking-wide text-primary">
                      {day.dayOfWeek.slice(0, 3)}
                    </p>
                    <p className="text-sm font-extrabold text-navy">
                      {formatDate(day.date)}
                    </p>
                    {day.isDayOff && (
                      <span className="mt-1 inline-block rounded-full bg-amber-100 px-2 py-0.5 text-[10px] font-bold text-amber-800">
                        Day off
                      </span>
                    )}
                  </div>

                  <div className="mt-2.5 flex-1 space-y-2">
                    {day.appointments.length === 0 ? (
                      <p className="text-[11px] text-muted">No visits</p>
                    ) : (
                      day.appointments.map((appt) => (
                        <Link
                          key={appt.appointmentId}
                          href={`/doctor/appointments/${appt.appointmentId}`}
                          className="block rounded-xl border border-blue-100 bg-white p-2 text-xs transition-colors hover:border-primary hover:bg-sky-50"
                        >
                          <p className="font-bold text-primary">
                            {formatTime(appt.startTimeUtc)}
                          </p>
                          <p className="truncate font-semibold text-navy">
                            {appt.patientName}
                          </p>
                          <div className="mt-1">
                            <StatusBadge status={appt.status} />
                          </div>
                        </Link>
                      ))
                    )}
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </section>
    </div>
  );
}
