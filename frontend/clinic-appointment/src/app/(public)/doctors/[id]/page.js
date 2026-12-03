"use client";

import { useParams } from "next/navigation";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { ArrowLeft, Mail, Phone } from "lucide-react";
import Card from "@/components/ui/Card";
import Pill from "@/components/ui/Pill";
import Button from "@/components/ui/Button";
import Skeleton from "@/components/ui/Skeleton";
import ErrorState from "@/components/ui/ErrorState";
import DoctorPhoto from "@/components/ui/DoctorPhoto";
import { useAuth } from "@/features/auth/AuthProvider";
import { getBookAppointmentTarget } from "@/components/layout/navigation";
import { getDoctorById } from "@/lib/api/doctors";

export default function DoctorProfilePage() {
  const params = useParams();
  const doctorId = typeof params?.id === "string" ? params.id : "";
  const { role } = useAuth();

  const doctorQuery = useQuery({
    queryKey: ["doctors", "detail", doctorId],
    queryFn: () => getDoctorById(doctorId),
    enabled: Boolean(doctorId),
  });

  const doctor = doctorQuery.data;
  const bookTarget = getBookAppointmentTarget(role, doctorId);

  return (
    <main className="mx-auto max-w-5xl px-4 py-10 sm:px-6 lg:px-8">
      <Link
        href="/doctors"
        className="inline-flex items-center gap-1.5 text-sm font-semibold text-primary hover:text-bright"
      >
        <ArrowLeft className="h-4 w-4" aria-hidden="true" />
        <span>Back to doctors</span>
      </Link>

      {doctorQuery.isLoading ? (
        <Card padding="lg" className="mt-6">
          <div className="grid gap-8 md:grid-cols-12">
            <Skeleton className="aspect-[4/5] w-full rounded-2xl md:col-span-5" />
            <div className="space-y-4 md:col-span-7">
              <Skeleton className="h-8 w-2/3" />
              <Skeleton className="h-6 w-32 rounded-full" />
              <Skeleton className="h-24 w-full" />
              <Skeleton className="h-11 w-48 rounded-full" />
            </div>
          </div>
        </Card>
      ) : doctorQuery.isError || !doctor ? (
        <div className="mt-6">
          <ErrorState
            title="Doctor profile unavailable"
            message={
              doctorQuery.error?.message ||
              "We could not find this doctor's profile."
            }
            onRetry={() => doctorQuery.refetch()}
          />
        </div>
      ) : (
        <Card padding="lg" className="mt-6 rounded-3xl">
          <div className="grid gap-8 md:grid-cols-12 md:items-start">
            <div className="relative aspect-[4/5] w-full overflow-hidden rounded-2xl bg-sky-50 md:col-span-5">
              <DoctorPhoto
                src={doctor.photoUrl}
                alt={`Dr. ${doctor.fullName}`}
                priority
                sizes="(max-width: 768px) 100vw, 400px"
              />
            </div>

            <div className="space-y-5 md:col-span-7">
              <div className="space-y-2.5">
                <Pill variant="soft">{doctor.specialtyName}</Pill>
                <h1 className="text-3xl font-extrabold tracking-tight text-navy">
                  {doctor.fullName}
                </h1>
                {doctor.specialtyDescription && (
                  <p className="text-sm font-medium text-muted">
                    {doctor.specialtyDescription}
                  </p>
                )}
              </div>

              <div className="border-t border-blue-100 pt-4">
                <h2 className="text-sm font-bold uppercase tracking-wide text-navy">
                  About
                </h2>
                <p className="mt-2 whitespace-pre-line text-sm leading-relaxed text-muted sm:text-base">
                  {doctor.bio ||
                    "Specialist physician providing patient-centered care at CarePoint Clinic."}
                </p>
              </div>

              {(doctor.email || doctor.phoneNumber) && (
                <div className="space-y-2 rounded-2xl bg-sky-50 p-4 text-sm text-navy">
                  <p className="text-xs font-bold uppercase tracking-wide text-muted">
                    Contact Information
                  </p>
                  {doctor.email && (
                    <p className="flex items-center gap-2">
                      <Mail
                        className="h-4 w-4 text-primary"
                        aria-hidden="true"
                      />
                      <span>{doctor.email}</span>
                    </p>
                  )}
                  {doctor.phoneNumber && (
                    <p className="flex items-center gap-2">
                      <Phone
                        className="h-4 w-4 text-primary"
                        aria-hidden="true"
                      />
                      <span>{doctor.phoneNumber}</span>
                    </p>
                  )}
                </div>
              )}

              {bookTarget.visible && (
                <div className="pt-2">
                  <Button
                    href={bookTarget.href}
                    variant="primary"
                    size="lg"
                    rightArrow
                  >
                    Book Appointment
                  </Button>
                </div>
              )}
            </div>
          </div>
        </Card>
      )}
    </main>
  );
}
