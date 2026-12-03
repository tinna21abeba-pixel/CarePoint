"use client";

import Skeleton from "@/components/ui/Skeleton";
import ErrorState from "@/components/ui/ErrorState";
import { useAuth } from "@/features/auth/AuthProvider";
import DoctorScheduleManager from "@/features/schedules/DoctorScheduleManager";

export default function DoctorSchedulePage() {
  const { doctorId, loading } = useAuth();

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
          Schedule &amp; Days Off
        </h1>
        <p className="mt-1 text-sm text-muted">
          Manage your weekly working hours and upcoming leave dates.
        </p>
      </div>

      {loading ? (
        <Skeleton className="h-64 rounded-3xl" />
      ) : !doctorId ? (
        <ErrorState
          title="Doctor profile not linked"
          message="Could not determine your doctor ID from your session."
        />
      ) : (
        <DoctorScheduleManager doctorId={doctorId} />
      )}
    </div>
  );
}
