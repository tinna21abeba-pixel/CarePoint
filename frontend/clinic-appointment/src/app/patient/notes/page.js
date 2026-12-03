"use client";

import { useQuery } from "@tanstack/react-query";
import Card from "@/components/ui/Card";
import StatusBadge from "@/components/ui/StatusBadge";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import { getMyVisitNotes } from "@/lib/api/visitNotes";
import { getMyVisitHistory } from "@/lib/api/patients";
import { formatDate, formatDateTime, formatTime } from "@/lib/time";

export default function PatientNotesPage() {
  const notesQuery = useQuery({
    queryKey: ["visit-notes", "me"],
    queryFn: getMyVisitNotes,
  });

  const historyQuery = useQuery({
    queryKey: ["patients", "me", "visit-history"],
    queryFn: getMyVisitHistory,
  });

  const notes = notesQuery.data || [];
  const historyWithSummaries = (historyQuery.data || []).filter(
    (item) => item.visitSummary
  );

  const isLoading = notesQuery.isLoading || historyQuery.isLoading;
  const error = notesQuery.error || historyQuery.error;

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
          Visit Notes &amp; Summaries
        </h1>
        <p className="mt-1 text-sm text-muted">
          Read-only clinical notes written by your treating physicians.
        </p>
      </div>

      {isLoading ? (
        <div className="space-y-4">
          <Skeleton className="h-32 w-full rounded-3xl" />
          <Skeleton className="h-32 w-full rounded-3xl" />
        </div>
      ) : error ? (
        <ErrorState
          title="Could not load visit notes"
          message={error?.message}
          onRetry={() => {
            notesQuery.refetch();
            historyQuery.refetch();
          }}
        />
      ) : (
        <>
          <section className="space-y-3">
            <h2 className="text-lg font-bold text-navy">Doctor Visit Notes</h2>
            {notes.length === 0 ? (
              <EmptyState
                title="No visit notes yet"
                description="Private visit notes recorded after completed visits will appear here."
              />
            ) : (
              <div className="space-y-4">
                {notes.map((item) => (
                  <Card
                    key={item.visitNoteId}
                    padding="md"
                    className="rounded-3xl"
                  >
                    <div className="flex flex-wrap items-start justify-between gap-2">
                      <div>
                        <h3 className="text-base font-bold text-navy">
                          {item.doctorName}
                        </h3>
                        <p className="text-xs text-muted">
                          Patient: {item.patientName} · Visit:{" "}
                          {formatDate(item.appointmentStartTimeUtc)} at{" "}
                          {formatTime(item.appointmentStartTimeUtc)}
                        </p>
                      </div>
                      <span className="text-xs text-muted">
                        Updated{" "}
                        {formatDateTime(item.updatedAt || item.createdAt)}
                      </span>
                    </div>
                    <p className="mt-3 whitespace-pre-line rounded-2xl bg-sky-50/70 p-4 text-sm leading-relaxed text-navy">
                      {item.note}
                    </p>
                  </Card>
                ))}
              </div>
            )}
          </section>

          <section className="space-y-3">
            <h2 className="text-lg font-bold text-navy">
              Visit History Summaries
            </h2>
            {historyWithSummaries.length === 0 ? (
              <EmptyState
                title="No visit summaries available"
                description="Summaries from your completed clinic visits will appear here."
              />
            ) : (
              <div className="space-y-4">
                {historyWithSummaries.map((visit) => (
                  <Card
                    key={visit.appointmentId}
                    padding="md"
                    className="rounded-3xl"
                  >
                    <div className="flex flex-wrap items-start justify-between gap-2">
                      <div>
                        <h3 className="text-base font-bold text-navy">
                          {visit.doctorName}
                        </h3>
                        <p className="text-xs font-medium text-primary">
                          {visit.specialtyName}
                        </p>
                        <p className="mt-0.5 text-xs text-muted">
                          {formatDate(visit.startTimeUtc)} ·{" "}
                          {formatTime(visit.startTimeUtc)}
                        </p>
                      </div>
                      <StatusBadge status={visit.status} />
                    </div>
                    <p className="mt-3 whitespace-pre-line rounded-2xl bg-sky-50/70 p-4 text-sm leading-relaxed text-navy">
                      {visit.visitSummary}
                    </p>
                  </Card>
                ))}
              </div>
            )}
          </section>
        </>
      )}
    </div>
  );
}
