"use client";

import { useMemo } from "react";
import { useQuery } from "@tanstack/react-query";
import Input from "@/components/ui/Input";
import Skeleton from "@/components/ui/Skeleton";
import ErrorState from "@/components/ui/ErrorState";
import { MAX_BOOKING_DAYS } from "@/lib/config";
import { getBookingDateLimits } from "@/lib/bookingRules";
import { getDoctorAvailableSlots } from "@/lib/api/doctors";
import { addDays, formatDate, formatTime } from "@/lib/time";
import { useLanguage } from "@/lib/i18n/LanguageProvider";

export default function SlotPicker({
  doctorId,
  patientId,
  selectedDate,
  onDateChange,
  selectedSlot,
  onSelectSlot,
}) {
  const { t } = useLanguage();
  const { minDate, maxDate } = useMemo(() => getBookingDateLimits(), []);

  const slotsQuery = useQuery({
    queryKey: ["available-slots", doctorId, selectedDate, patientId || ""],
    queryFn: () =>
      getDoctorAvailableSlots(doctorId, {
        date: selectedDate,
        patientId: patientId || undefined,
      }),
    enabled: Boolean(doctorId && selectedDate),
    retry: false,
  });

  const nextDaySuggestions = useMemo(() => {
    const base = selectedDate >= minDate ? selectedDate : minDate;
    return [1, 2, 3, 4]
      .map((offset) => addDays(base, offset))
      .filter((d) => d <= maxDate);
  }, [selectedDate, minDate, maxDate]);

  const data = slotsQuery.data;
  const slots = data?.slots || [];

  return (
    <div className="space-y-5">
      <div>
        <Input
          label={t("booking.appointmentDateLabel")}
          type="date"
          min={minDate}
          max={maxDate}
          value={selectedDate}
          onChange={(e) => {
            onDateChange(e.target.value);
            onSelectSlot(null);
          }}
          hint={t("booking.appointmentDateHint", { days: MAX_BOOKING_DAYS })}
          required
        />
      </div>

      <div>
        <p className="mb-2.5 text-sm font-semibold text-navy">
          {t("booking.availableTimesHeading", {
            date: formatDate(selectedDate),
          })}
        </p>

        {slotsQuery.isLoading ? (
          <div className="grid grid-cols-3 gap-2.5 sm:grid-cols-4">
            {Array.from({ length: 8 }).map((_, idx) => (
              <Skeleton key={idx} className="h-10 rounded-full" />
            ))}
          </div>
        ) : slotsQuery.isError ? (
          <ErrorState
            title={t("booking.slotsErrorTitle")}
            message={slotsQuery.error?.message}
            onRetry={() => slotsQuery.refetch()}
          />
        ) : data?.isDayOff || slots.length === 0 ? (
          <div className="space-y-3 rounded-2xl border border-dashed border-blue-200 bg-sky-50/60 p-4">
            <p className="text-sm font-semibold text-navy">
              {data?.unavailableReason || t("booking.noSlotsDefault")}
            </p>
            {nextDaySuggestions.length > 0 && (
              <div className="space-y-2">
                <p className="text-xs text-muted">{t("booking.tryNextDays")}</p>
                <div className="flex flex-wrap gap-2">
                  {nextDaySuggestions.map((nextDate) => (
                    <button
                      key={nextDate}
                      type="button"
                      onClick={() => {
                        onDateChange(nextDate);
                        onSelectSlot(null);
                      }}
                      className="rounded-full border border-blue-200 bg-white px-3.5 py-1.5 text-xs font-semibold text-primary hover:bg-sky-100 cursor-pointer"
                    >
                      {formatDate(nextDate)}
                    </button>
                  ))}
                </div>
              </div>
            )}
          </div>
        ) : (
          <div className="grid grid-cols-2 gap-2.5 sm:grid-cols-4">
            {slots.map((slot) => {
              const isSelected =
                selectedSlot?.startTimeUtc === slot.startTimeUtc;
              return (
                <button
                  key={slot.startTimeUtc}
                  type="button"
                  onClick={() => onSelectSlot(slot)}
                  className={`rounded-full border px-3 py-2 text-sm font-semibold transition-all cursor-pointer ${
                    isSelected
                      ? "border-primary bg-primary text-white shadow-sm"
                      : "border-blue-100 bg-white text-navy hover:border-primary hover:bg-sky-50"
                  }`}
                >
                  {formatTime(slot.startTimeUtc)}
                </button>
              );
            })}
          </div>
        )}
      </div>
    </div>
  );
}
