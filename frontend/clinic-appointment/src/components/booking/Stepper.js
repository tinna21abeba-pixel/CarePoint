"use client";

import { Check } from "lucide-react";
import { useLanguage } from "@/lib/i18n/LanguageProvider";

export default function Stepper({ steps, currentStep }) {
  const { t } = useLanguage();
  const activeStep = steps.find((s) => s.number === currentStep);

  return (
    <div className="space-y-2.5">
      <ol
        aria-label="Booking progress"
        className="grid grid-cols-4 gap-2 sm:gap-3"
      >
        {steps.map((step) => {
          const isDone = step.number < currentStep;
          const isCurrent = step.number === currentStep;

          return (
            <li
              key={step.number}
              className={`flex items-center gap-2 rounded-2xl border px-2.5 py-2 text-xs transition-colors sm:px-3 sm:py-2.5 ${
                isCurrent
                  ? "border-primary bg-sky-50 font-bold text-primary"
                  : isDone
                    ? "border-emerald-200 bg-emerald-50/70 font-semibold text-emerald-700"
                    : "border-blue-100 bg-white text-muted"
              }`}
            >
              <span
                className={`inline-flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-xs font-bold ${
                  isCurrent
                    ? "bg-primary text-white"
                    : isDone
                      ? "bg-emerald-600 text-white"
                      : "bg-sky-100 text-navy"
                }`}
              >
                {isDone ? (
                  <Check className="h-3.5 w-3.5" aria-hidden="true" />
                ) : (
                  step.number
                )}
              </span>
              <span className="hidden truncate sm:inline">{step.title}</span>
            </li>
          );
        })}
      </ol>
      {activeStep && (
        <p className="text-xs font-semibold text-primary sm:hidden">
          {t("booking.stepProgress", {
            step: activeStep.number,
            total: steps.length,
            title: activeStep.title,
          })}
        </p>
      )}
    </div>
  );
}
