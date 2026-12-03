"use client";

import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Check, Search } from "lucide-react";
import Select from "@/components/ui/Select";
import Pill from "@/components/ui/Pill";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import DoctorPhoto from "@/components/ui/DoctorPhoto";
import { getDoctors } from "@/lib/api/doctors";
import { getSpecialties } from "@/lib/api/specialties";
import { useLanguage } from "@/lib/i18n/LanguageProvider";

export default function DoctorPicker({ selectedDoctorId, onSelectDoctor }) {
  const { t } = useLanguage();
  const [searchInput, setSearchInput] = useState("");
  const [debouncedSearch, setDebouncedSearch] = useState("");
  const [specialtyId, setSpecialtyId] = useState("");

  useEffect(() => {
    const timer = setTimeout(() => {
      setDebouncedSearch(searchInput.trim());
    }, 300);
    return () => clearTimeout(timer);
  }, [searchInput]);

  const specialtiesQuery = useQuery({
    queryKey: ["specialties", "booking"],
    queryFn: () => getSpecialties(),
  });

  const doctorsQuery = useQuery({
    queryKey: ["doctors", "booking", { name: debouncedSearch, specialtyId }],
    queryFn: () =>
      getDoctors({
        name: debouncedSearch || undefined,
        specialtyId: specialtyId || undefined,
      }),
  });

  const specialties = specialtiesQuery.data || [];
  const doctors = doctorsQuery.data || [];

  return (
    <div className="space-y-4">
      <div>
        <h2 className="text-lg font-bold text-navy">
          {t("booking.chooseDoctorTitle")}
        </h2>
        <p className="text-sm text-muted">
          {t("booking.chooseDoctorSubtitle")}
        </p>
      </div>

      <div className="grid gap-3 sm:grid-cols-12">
        <div className="relative sm:col-span-7">
          <input
            type="search"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            placeholder={t("booking.searchDoctorPlaceholder")}
            aria-label={t("booking.searchDoctorPlaceholder")}
            className="w-full rounded-xl border border-blue-100 bg-white py-2.5 pr-10 pl-3.5 text-sm text-navy placeholder:text-slate-400"
          />
          <Search
            className="pointer-events-none absolute top-1/2 right-3.5 h-4 w-4 -translate-y-1/2 text-muted"
            aria-hidden="true"
          />
        </div>

        <div className="sm:col-span-5">
          <Select
            aria-label={t("booking.allSpecialties")}
            value={specialtyId}
            onChange={(e) => setSpecialtyId(e.target.value)}
          >
            <option value="">{t("booking.allSpecialties")}</option>
            {specialties.map((s) => (
              <option key={s.specialtyId} value={s.specialtyId}>
                {s.name}
              </option>
            ))}
          </Select>
        </div>
      </div>

      {doctorsQuery.isLoading ? (
        <div className="space-y-3">
          {Array.from({ length: 4 }).map((_, idx) => (
            <Skeleton key={idx} className="h-20 w-full rounded-2xl" />
          ))}
        </div>
      ) : doctorsQuery.isError ? (
        <ErrorState
          title={t("booking.doctorsLoadError")}
          message={doctorsQuery.error?.message}
          onRetry={() => doctorsQuery.refetch()}
        />
      ) : doctors.length === 0 ? (
        <EmptyState
          title={t("booking.doctorsEmptyTitle")}
          description={t("booking.doctorsEmptyDesc")}
        />
      ) : (
        <div className="grid max-h-[420px] gap-3 overflow-y-auto pr-1">
          {doctors.map((doc) => {
            const isSelected = doc.doctorId === selectedDoctorId;
            return (
              <button
                key={doc.doctorId}
                type="button"
                onClick={() => onSelectDoctor(doc)}
                className={`flex w-full items-center gap-3.5 rounded-2xl border p-3 text-left transition-all cursor-pointer ${
                  isSelected
                    ? "border-primary bg-sky-50/90 ring-1 ring-primary"
                    : "border-blue-100 bg-white hover:border-blue-200 hover:bg-sky-50/40"
                }`}
              >
                <div className="relative h-14 w-14 shrink-0 overflow-hidden rounded-xl bg-sky-50">
                  <DoctorPhoto
                    src={doc.photoUrl}
                    alt={`Dr. ${doc.fullName}`}
                    sizes="56px"
                  />
                </div>
                <div className="min-w-0 flex-1">
                  <p className="truncate text-sm font-bold text-navy sm:text-base">
                    {doc.fullName}
                  </p>
                  <div className="mt-1 flex flex-wrap items-center gap-2">
                    <Pill variant="soft">{doc.specialtyName}</Pill>
                  </div>
                </div>
                <span
                  className={`inline-flex h-7 w-7 shrink-0 items-center justify-center rounded-full border ${
                    isSelected
                      ? "border-primary bg-primary text-white"
                      : "border-blue-200 bg-white text-transparent"
                  }`}
                >
                  <Check className="h-4 w-4" aria-hidden="true" />
                </span>
              </button>
            );
          })}
        </div>
      )}
    </div>
  );
}
