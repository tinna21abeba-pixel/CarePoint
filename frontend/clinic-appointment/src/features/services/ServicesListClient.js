"use client";

import { useQuery } from "@tanstack/react-query";
import Card from "@/components/ui/Card";
import Pill from "@/components/ui/Pill";
import Button from "@/components/ui/Button";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import { getSpecialties } from "@/lib/api/specialties";

export default function ServicesListClient() {
  const specialtiesQuery = useQuery({
    queryKey: ["specialties", "services-page"],
    queryFn: () => getSpecialties(),
  });

  const specialties = specialtiesQuery.data || [];

  if (specialtiesQuery.isLoading) {
    return (
      <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
        {Array.from({ length: 6 }).map((_, idx) => (
          <Skeleton key={idx} className="h-48 rounded-3xl" />
        ))}
      </div>
    );
  }

  if (specialtiesQuery.isError) {
    return (
      <ErrorState
        title="Could not load clinic services"
        message={specialtiesQuery.error?.message}
        onRetry={() => specialtiesQuery.refetch()}
      />
    );
  }

  if (specialties.length === 0) {
    return (
      <EmptyState
        title="No medical specialties listed yet"
        description="Our clinical departments will appear here once configured."
      />
    );
  }

  return (
    <div className="grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
      {specialties.map((spec) => (
        <Card
          key={spec.specialtyId}
          padding="lg"
          hover
          className="flex flex-col justify-between rounded-3xl"
        >
          <div>
            <Pill variant="soft">
              {spec.doctorCount} specialist{spec.doctorCount === 1 ? "" : "s"}
            </Pill>
            <h2 className="mt-3 text-xl font-bold text-navy">{spec.name}</h2>
            <p className="mt-2 text-sm leading-relaxed text-muted">
              {spec.description ||
                "Comprehensive outpatient consultation, diagnosis, and follow-up care."}
            </p>
          </div>
          <div className="mt-6">
            <Button
              href={`/doctors?specialtyId=${encodeURIComponent(spec.specialtyId)}`}
              variant="secondary"
              size="sm"
              rightArrow
            >
              View Specialists
            </Button>
          </div>
        </Card>
      ))}
    </div>
  );
}
