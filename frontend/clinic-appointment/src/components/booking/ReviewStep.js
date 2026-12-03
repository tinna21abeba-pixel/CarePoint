"use client";

import Button from "@/components/ui/Button";
import { formatDate, formatTime } from "@/lib/time";
import { useLanguage } from "@/lib/i18n/LanguageProvider";

export default function ReviewStep({
  doctorName,
  specialtyName,
  selectedDate,
  slot,
  patientLabel,
  visitReason,
  errorMessage,
  submitting,
  onConfirm,
}) {
  const { t } = useLanguage();

  return (
    <div className="space-y-5">
      <div>
        <h2 className="text-lg font-bold text-navy">
          {t("booking.reviewTitle")}
        </h2>
        <p className="text-sm text-muted">{t("booking.reviewSubtitle")}</p>
      </div>

      <dl className="divide-y divide-blue-100 rounded-2xl border border-blue-100 bg-sky-50/50 text-sm">
        <div className="flex flex-wrap justify-between gap-2 px-4 py-3">
          <dt className="font-medium text-muted">{t("booking.labelDoctor")}</dt>
          <dd className="text-right font-bold text-navy">
            {doctorName}
            {specialtyName && (
              <span className="block text-xs font-medium text-primary">
                {specialtyName}
              </span>
            )}
          </dd>
        </div>
        <div className="flex flex-wrap justify-between gap-2 px-4 py-3">
          <dt className="font-medium text-muted">{t("booking.labelDate")}</dt>
          <dd className="font-bold text-navy">{formatDate(selectedDate)}</dd>
        </div>
        <div className="flex flex-wrap justify-between gap-2 px-4 py-3">
          <dt className="font-medium text-muted">{t("booking.labelTime")}</dt>
          <dd className="font-bold text-navy">
            {formatTime(slot.startTimeUtc)} – {formatTime(slot.endTimeUtc)}
          </dd>
        </div>
        <div className="flex flex-wrap justify-between gap-2 px-4 py-3">
          <dt className="font-medium text-muted">
            {t("booking.labelPatient")}
          </dt>
          <dd className="font-bold text-navy">{patientLabel}</dd>
        </div>
        <div className="flex flex-wrap justify-between gap-2 px-4 py-3">
          <dt className="font-medium text-muted">{t("booking.labelReason")}</dt>
          <dd className="max-w-sm text-right font-medium text-navy">
            {visitReason.trim() || t("booking.reasonNone")}
          </dd>
        </div>
      </dl>

      {errorMessage && (
        <div
          role="alert"
          className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-danger"
        >
          {errorMessage}
        </div>
      )}

      <Button
        type="button"
        variant="primary"
        size="lg"
        rightArrow
        loading={submitting}
        onClick={onConfirm}
        className="w-full"
      >
        {t("booking.confirmBtn")}
      </Button>
    </div>
  );
}
