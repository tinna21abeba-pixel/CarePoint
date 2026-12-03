"use client";

import { Star, Users } from "lucide-react";
import { useLanguage } from "@/lib/i18n/LanguageProvider";

export default function TrustCard() {
  const { t } = useLanguage();

  return (
    <div className="inline-flex items-center gap-3 rounded-2xl border border-white/80 bg-white/95 px-4 py-3 shadow-card backdrop-blur-sm">
      <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-full bg-sky-100 text-primary">
        <Users className="h-5 w-5" aria-hidden="true" />
      </div>
      <div>
        <p className="text-xs font-medium leading-tight text-muted">
          {t("home.trustTop")}
        </p>
        <p className="text-sm font-extrabold leading-tight text-navy">
          {t("home.trustCount")}
        </p>
        <div
          className="mt-1 flex items-center gap-0.5"
          aria-label="5 out of 5 stars"
        >
          {Array.from({ length: 5 }).map((_, idx) => (
            <Star
              key={idx}
              className="h-3.5 w-3.5 fill-star text-star"
              aria-hidden="true"
            />
          ))}
        </div>
      </div>
    </div>
  );
}
