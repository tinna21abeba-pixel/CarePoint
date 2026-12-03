"use client";

import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import Card from "@/components/ui/Card";
import Select from "@/components/ui/Select";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import DoctorScheduleManager from "@/features/schedules/DoctorScheduleManager";
import { getDoctors } from "@/lib/api/doctors";

export default function AdminSchedulesPage() {
  const [selectedDoctorId, setSelectedDoctorId] = useState("");

  const doctorsQuery = useQuery({
    queryKey: ["doctors", "admin-schedules"],
    queryFn: () => getDoctors({ includeInactive: true }),
  });

  const doctors = doctorsQuery.data || [];
  const activeDoctorId = selectedDoctorId || doctors[0]?.doctorId || "";

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
          Doctor Schedules &amp; Days Off
        </h1>
        <p className="mt-1 text-sm text-muted">
          Select a physician to manage their weekly working hours and leave
          dates.
        </p>
      </div>

      {doctorsQuery.isLoading ? (
        <Skeleton className="h-24 rounded-3xl" />
      ) : doctorsQuery.isError ? (
        <ErrorState
          title="Could not load doctors"
          message={doctorsQuery.error?.message}
          onRetry={() => doctorsQuery.refetch()}
        />
      ) : doctors.length === 0 ? (
        <EmptyState
          title="No doctors available"
          description="Add a doctor first before configuring working schedules."
        />
      ) : (
        <>
          <Card padding="md" className="max-w-md rounded-3xl">
            <Select
              label="Select Doctor"
              value={activeDoctorId}
              onChange={(e) => setSelectedDoctorId(e.target.value)}
            >
              {doctors.map((doc) => (
                <option key={doc.doctorId} value={doc.doctorId}>
                  {doc.fullName} — {doc.specialtyName}
                  {!doc.isActive ? " (Inactive)" : ""}
                </option>
              ))}
            </Select>
          </Card>

          {activeDoctorId && (
            <DoctorScheduleManager doctorId={activeDoctorId} />
          )}
        </>
      )}
    </div>
  );
}
