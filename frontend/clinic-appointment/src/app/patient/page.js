"use client";

import { useMemo, useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, Calendar, Clock } from "lucide-react";
import Card from "@/components/ui/Card";
import Button from "@/components/ui/Button";
import StatusBadge from "@/components/ui/StatusBadge";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import { useAuth } from "@/features/auth/AuthProvider";
import { getAppointments } from "@/lib/api/appointments";
import { formatDate, formatTime, parseUtc } from "@/lib/time";

export default function PatientDashboardPage() {
  const { user } = useAuth();
  const [mountTime] = useState(() => Date.now());

  const appointmentsQuery = useQuery({
    queryKey: ["appointments", "patient-dashboard"],
    queryFn: () => getAppointments(),
  });

  const referenceNow = appointmentsQuery.dataUpdatedAt || mountTime;

  const { nextAppointment, upcomingList, pastVisits } = useMemo(() => {
    const items = appointmentsQuery.data || [];
    const upcoming = [];
    const past = [];

    for (const appt of items) {
      const startMs = parseUtc(appt.startTimeUtc)?.getTime() || 0;
      const isUpcomingStatus =
        appt.status === "Confirmed" || appt.status === "CheckedIn";

      if (isUpcomingStatus && startMs > referenceNow) {
        upcoming.push(appt);
      } else if (
        appt.status === "Completed" ||
        appt.status === "NoShow" ||
        (appt.status !== "Cancelled" && startMs <= referenceNow)
      ) {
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

    return {
      nextAppointment: upcoming[0] || null,
      upcomingList: upcoming,
      pastVisits: past.slice(0, 5),
    };
  }, [appointmentsQuery.data, referenceNow]);

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
            Welcome, {user?.fullName || "Patient"}
          </h1>
          <p className="mt-1 text-sm text-muted">
            Overview of your upcoming visits and recent clinic history.
          </p>
        </div>
        <Button href="/patient/book" variant="primary" size="md" rightArrow>
          Book Appointment
        </Button>
      </div>

      {appointmentsQuery.isLoading ? (
        <div className="space-y-4">
          <Skeleton className="h-40 w-full rounded-3xl" />
          <Skeleton className="h-48 w-full rounded-3xl" />
        </div>
      ) : appointmentsQuery.isError ? (
        <ErrorState
          title="Unable to load your dashboard"
          message={appointmentsQuery.error?.message}
          onRetry={() => appointmentsQuery.refetch()}
        />
      ) : (
        <>
          <section aria-labelledby="next-appt-heading">
            <h2
              id="next-appt-heading"
              className="mb-3 text-sm font-bold uppercase tracking-wider text-muted"
            >
              Next appointment
            </h2>
            {nextAppointment ? (
              <div className="rounded-3xl border border-blue-200 bg-gradient-to-br from-white via-sky-50/80 to-sky-100/80 p-6 shadow-card">
                <div className="flex flex-wrap items-start justify-between gap-4">
                  <div className="space-y-2">
                    <StatusBadge status={nextAppointment.status} />
                    <h3 className="text-xl font-extrabold text-navy">
                      {nextAppointment.doctorName}
                    </h3>
                    <p className="text-sm font-semibold text-primary">
                      {nextAppointment.specialtyName}
                    </p>
                    <p className="text-xs text-muted">
                      Patient: {nextAppointment.patientName}
                    </p>
                  </div>

                  <div className="space-y-1.5 rounded-2xl bg-white/90 px-4 py-3 text-sm shadow-xs">
                    <p className="flex items-center gap-2 font-bold text-navy">
                      <Calendar
                        className="h-4 w-4 text-primary"
                        aria-hidden="true"
                      />
                      <span>{formatDate(nextAppointment.startTimeUtc)}</span>
                    </p>
                    <p className="flex items-center gap-2 font-semibold text-muted">
                      <Clock
                        className="h-4 w-4 text-primary"
                        aria-hidden="true"
                      />
                      <span>
                        {formatTime(nextAppointment.startTimeUtc)} –{" "}
                        {formatTime(nextAppointment.endTimeUtc)}
                      </span>
                    </p>
                  </div>
                </div>

                {nextAppointment.visitReason && (
                  <p className="mt-4 rounded-xl bg-white/80 px-3.5 py-2.5 text-xs text-muted">
                    <span className="font-semibold text-navy">Reason:</span>{" "}
                    {nextAppointment.visitReason}
                  </p>
                )}

                <div className="mt-4 flex justify-end">
                  <Link
                    href="/patient/appointments"
                    className="inline-flex items-center gap-1.5 text-sm font-semibold text-primary hover:text-bright"
                  >
                    <span>Manage appointments</span>
                    <ArrowRight className="h-4 w-4" aria-hidden="true" />
                  </Link>
                </div>
              </div>
            ) : (
              <EmptyState
                title="No upcoming appointments"
                description="You have no scheduled clinic visits ahead. Book a new appointment anytime."
                action={
                  <Button
                    href="/patient/book"
                    variant="primary"
                    size="sm"
                    rightArrow
                  >
                    Book Appointment
                  </Button>
                }
              />
            )}
          </section>

          <div className="grid gap-6 lg:grid-cols-2">
            <Card padding="md" className="rounded-3xl">
              <div className="flex items-center justify-between gap-2">
                <h2 className="text-lg font-bold text-navy">
                  Upcoming Appointments
                </h2>
                <Link
                  href="/patient/appointments"
                  className="text-xs font-semibold text-primary hover:underline"
                >
                  View all
                </Link>
              </div>
              {upcomingList.length === 0 ? (
                <p className="mt-4 text-sm text-muted">
                  No upcoming appointments scheduled.
                </p>
              ) : (
                <ul className="mt-4 divide-y divide-blue-50">
                  {upcomingList.map((appt) => (
                    <li
                      key={appt.appointmentId}
                      className="flex flex-wrap items-center justify-between gap-2 py-3 text-sm"
                    >
                      <div>
                        <p className="font-bold text-navy">{appt.doctorName}</p>
                        <p className="text-xs text-muted">
                          {appt.specialtyName} · {appt.patientName}
                        </p>
                      </div>
                      <div className="text-right">
                        <p className="font-semibold text-navy">
                          {formatDate(appt.startTimeUtc)}
                        </p>
                        <p className="text-xs text-muted">
                          {formatTime(appt.startTimeUtc)}
                        </p>
                      </div>
                    </li>
                  ))}
                </ul>
              )}
            </Card>

            <Card padding="md" className="rounded-3xl">
              <div className="flex items-center justify-between gap-2">
                <h2 className="text-lg font-bold text-navy">
                  Recent Past Visits
                </h2>
                <Link
                  href="/patient/notes"
                  className="text-xs font-semibold text-primary hover:underline"
                >
                  Visit notes
                </Link>
              </div>
              {pastVisits.length === 0 ? (
                <p className="mt-4 text-sm text-muted">
                  No past visits recorded yet.
                </p>
              ) : (
                <ul className="mt-4 divide-y divide-blue-50">
                  {pastVisits.map((appt) => (
                    <li
                      key={appt.appointmentId}
                      className="flex flex-wrap items-center justify-between gap-2 py-3 text-sm"
                    >
                      <div>
                        <p className="font-bold text-navy">{appt.doctorName}</p>
                        <p className="text-xs text-muted">
                          {formatDate(appt.startTimeUtc)} at{" "}
                          {formatTime(appt.startTimeUtc)}
                        </p>
                      </div>
                      <StatusBadge status={appt.status} />
                    </li>
                  ))}
                </ul>
              )}
            </Card>
          </div>
        </>
      )}
    </div>
  );
}
