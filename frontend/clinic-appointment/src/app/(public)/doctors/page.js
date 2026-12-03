"use client";

import { Suspense, useEffect, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { Search } from "lucide-react";
import Card from "@/components/ui/Card";
import Pill from "@/components/ui/Pill";
import Button from "@/components/ui/Button";
import Select from "@/components/ui/Select";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import DoctorPhoto from "@/components/ui/DoctorPhoto";
import { useAuth } from "@/features/auth/AuthProvider";
import { getBookAppointmentTarget } from "@/components/layout/navigation";
import { getDoctors } from "@/lib/api/doctors";
import { getSpecialties } from "@/lib/api/specialties";

function DoctorsDirectoryContent() {
  const router = useRouter();
  const pathname = usePathname() || "/doctors";
  const searchParams = useSearchParams();
  const { role } = useAuth();

  const urlName = searchParams.get("name") || "";
  const specialtyId = searchParams.get("specialtyId") || "";

  const [nameInput, setNameInput] = useState(urlName);

  useEffect(() => {
    const trimmed = nameInput.trim();
    if (trimmed === urlName) return;

    const timer = setTimeout(() => {
      const params = new URLSearchParams();
      if (trimmed) params.set("name", trimmed);
      if (specialtyId) params.set("specialtyId", specialtyId);
      const nextUrl = params.toString() ? `${pathname}?${params.toString()}` : pathname;
      router.replace(nextUrl, { scroll: false });
    }, 300);

    return () => clearTimeout(timer);
  }, [nameInput, urlName, specialtyId, pathname, router]);

  const specialtiesQuery = useQuery({
    queryKey: ["specialties", "public"],
    queryFn: () => getSpecialties(),
  });

  const doctorsQuery = useQuery({
    queryKey: ["doctors", "list", { name: urlName, specialtyId }],
    queryFn: () =>
      getDoctors({
        name: urlName || undefined,
        specialtyId: specialtyId || undefined,
      }),
  });

  const specialties = specialtiesQuery.data || [];
  const doctors = doctorsQuery.data || [];

  const handleSpecialtyChange = (e) => {
    const nextSpec = e.target.value;
    const params = new URLSearchParams();
    if (nameInput.trim()) params.set("name", nameInput.trim());
    if (nextSpec) params.set("specialtyId", nextSpec);
    const nextUrl = params.toString() ? `${pathname}?${params.toString()}` : pathname;
    router.replace(nextUrl, { scroll: false });
  };

  const resetFilters = () => {
    setNameInput("");
    router.replace(pathname, { scroll: false });
  };

  return (
    <main className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
      <div className="space-y-2">
        <Pill>Medical Directory</Pill>
        <h1 className="text-3xl font-extrabold tracking-tight text-navy sm:text-4xl">
          Find a Doctor
        </h1>
        <p className="max-w-2xl text-sm text-muted sm:text-base">
          Search by specialist name or filter by medical department to book your
          clinic visit.
        </p>
      </div>

      <Card padding="md" className="mt-6">
        <div className="grid gap-4 sm:grid-cols-12 sm:items-end">
          <div className="sm:col-span-7">
            <label
              htmlFor="doctor-search"
              className="mb-1.5 block text-sm font-semibold text-navy"
            >
              Doctor Name
            </label>
            <div className="relative">
              <input
                id="doctor-search"
                type="search"
                value={nameInput}
                onChange={(e) => setNameInput(e.target.value)}
                placeholder="Search by doctor name..."
                className="w-full rounded-xl border border-blue-100 bg-white py-2.5 pr-10 pl-3.5 text-sm text-navy placeholder:text-slate-400 hover:border-blue-200"
              />
              <Search
                className="pointer-events-none absolute top-1/2 right-3.5 h-4 w-4 -translate-y-1/2 text-muted"
                aria-hidden="true"
              />
            </div>
          </div>

          <div className="sm:col-span-5">
            <Select
              label="Specialty"
              value={specialtyId}
              onChange={handleSpecialtyChange}
            >
              <option value="">All specialties</option>
              {specialties.map((spec) => (
                <option key={spec.specialtyId} value={spec.specialtyId}>
                  {spec.name}
                </option>
              ))}
            </Select>
          </div>
        </div>
      </Card>

      {doctorsQuery.isLoading ? (
        <div className="mt-8 grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
          {Array.from({ length: 8 }).map((_, idx) => (
            <Card key={idx} padding="sm" className="space-y-3">
              <Skeleton className="aspect-[4/5] w-full rounded-xl" />
              <Skeleton className="h-5 w-3/4" />
              <Skeleton className="h-5 w-1/3 rounded-full" />
              <Skeleton className="h-8 w-full" />
              <Skeleton className="h-9 w-full rounded-full" />
            </Card>
          ))}
        </div>
      ) : doctorsQuery.isError ? (
        <div className="mt-8">
          <ErrorState
            title="Could not load doctors"
            message={doctorsQuery.error?.message}
            onRetry={() => doctorsQuery.refetch()}
          />
        </div>
      ) : doctors.length === 0 ? (
        <div className="mt-8">
          <EmptyState
            title="No doctors found"
            description="Try clearing your search filter or choosing another medical specialty."
            action={
              (urlName || specialtyId) && (
                <Button variant="secondary" size="sm" onClick={resetFilters}>
                  Clear filters
                </Button>
              )
            }
          />
        </div>
      ) : (
        <div className="mt-8 grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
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
                  <div className="space-y-2">
                    <h2 className="text-lg font-bold text-navy">
                      {doctor.fullName}
                    </h2>
                    <Pill variant="soft">{doctor.specialtyName}</Pill>
                    <p className="line-clamp-2 text-sm text-muted">
                      {doctor.bio || "Experienced specialist at CarePoint Clinic."}
                    </p>
                  </div>

                  <div className="flex flex-col gap-2 pt-1">
                    <Button
                      href={`/doctors/${doctor.doctorId}`}
                      variant="ghost"
                      size="sm"
                      className="w-full border border-blue-100"
                    >
                      View profile
                    </Button>
                    {bookTarget.visible && (
                      <Button
                        href={bookTarget.href}
                        variant="primary"
                        size="sm"
                        rightArrow
                        className="w-full"
                      >
                        Book Appointment
                      </Button>
                    )}
                  </div>
                </div>
              </Card>
            );
          })}
        </div>
      )}
    </main>
  );
}

export default function DoctorsPage() {
  return (
    <Suspense
      fallback={
        <main className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
          <Skeleton className="h-10 w-64" />
          <Skeleton className="mt-6 h-24 w-full rounded-2xl" />
        </main>
      }
    >
      <DoctorsDirectoryContent />
    </Suspense>
  );
}
