"use client";

import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight } from "lucide-react";
import Card from "@/components/ui/Card";
import Button from "@/components/ui/Button";
import DoctorPhoto from "@/components/ui/DoctorPhoto";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import { useAuth } from "@/features/auth/AuthProvider";
import { getDoctors } from "@/lib/api/doctors";
import { getBookAppointmentTarget } from "@/components/layout/navigation";
import { useLanguage } from "@/lib/i18n/LanguageProvider";

export default function OurDoctors() {
  const { role } = useAuth();
  const { t } = useLanguage();

  const doctorsQuery = useQuery({
    queryKey: ["doctors", "home-preview"],
    queryFn: () => getDoctors(),
  });

  const doctors = (doctorsQuery.data || []).slice(0, 4);

  return (
    <section className="mx-auto max-w-7xl px-4 py-14 sm:px-6 sm:py-16 lg:px-8">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h2 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
            {t("home.doctorsHeading")}
          </h2>
          <p className="mt-1.5 text-sm text-muted sm:text-base">
            {t("home.doctorsSubtitle")}
          </p>
        </div>
        <Link
          href="/doctors"
          className="inline-flex items-center gap-1.5 text-sm font-semibold text-primary hover:text-bright"
        >
          <span>{t("home.viewAllDoctors")}</span>
          <ArrowRight className="h-4 w-4" aria-hidden="true" />
        </Link>
      </div>

      {doctorsQuery.isLoading ? (
        <div className="mt-8 grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
          {Array.from({ length: 4 }).map((_, idx) => (
            <Card key={idx} padding="sm" className="space-y-3">
              <Skeleton className="aspect-[4/5] w-full rounded-xl" />
              <Skeleton className="h-5 w-3/4" />
              <Skeleton className="h-4 w-1/2" />
              <Skeleton className="h-9 w-28 rounded-full" />
            </Card>
          ))}
        </div>
      ) : doctorsQuery.isError ? (
        <div className="mt-8">
          <ErrorState
            title={t("home.doctorsErrorTitle")}
            message={
              doctorsQuery.error?.message || t("home.doctorsErrorFallback")
            }
            onRetry={() => doctorsQuery.refetch()}
          />
        </div>
      ) : doctors.length === 0 ? (
        <div className="mt-8">
          <EmptyState
            title={t("home.doctorsEmptyTitle")}
            description={t("home.doctorsEmptyDesc")}
          />
        </div>
      ) : (
        <div className="mt-8 grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
          {doctors.map((doctor) => {
            const bookTarget = getBookAppointmentTarget(role, doctor.doctorId);

            return (
              <Card
                key={doctor.doctorId}
                padding="sm"
                hover
                className="flex flex-col"
              >
                <div className="relative aspect-[4/5] w-full overflow-hidden rounded-xl bg-sky-50">
                  <DoctorPhoto
                    src={doctor.photoUrl}
                    alt={`Dr. ${doctor.fullName}`}
                    sizes="(max-width: 640px) 100vw, (max-width: 1024px) 50vw, 25vw"
                  />
                </div>
                <div className="mt-4 flex flex-1 flex-col justify-between gap-4">
                  <div>
                    <h3 className="text-base font-bold text-navy">
                      {doctor.fullName}
                    </h3>
                    <p className="mt-0.5 text-sm font-medium text-primary">
                      {doctor.specialtyName}
                    </p>
                  </div>
                  {bookTarget.visible && (
                    <Button
                      href={bookTarget.href}
                      variant="primary"
                      size="sm"
                      rightArrow
                      className="w-full"
                    >
                      {t("home.bookShort")}
                    </Button>
                  )}
                </div>
              </Card>
            );
          })}
        </div>
      )}
    </section>
  );
}
