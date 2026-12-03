"use client";

import {
  CalendarCheck,
  HeartPulse,
  ShieldCheck,
  Stethoscope,
} from "lucide-react";
import { useLanguage } from "@/lib/i18n/LanguageProvider";

export default function FeatureCards() {
  const { t } = useLanguage();

  const features = [
    {
      icon: CalendarCheck,
      title: t("home.features.bookingTitle"),
      subtitle: t("home.features.bookingSub"),
    },
    {
      icon: Stethoscope,
      title: t("home.features.teamTitle"),
      subtitle: t("home.features.teamSub"),
    },
    {
      icon: ShieldCheck,
      title: t("home.features.secureTitle"),
      subtitle: t("home.features.secureSub"),
    },
    {
      icon: HeartPulse,
      title: t("home.features.careTitle"),
      subtitle: t("home.features.careSub"),
    },
  ];

  return (
    <div className="relative z-20 mx-auto -mt-12 max-w-6xl px-4 sm:-mt-14 sm:px-6 lg:px-8">
      <div className="grid grid-cols-2 gap-3 sm:gap-5 lg:grid-cols-4">
        {features.map((item, idx) => {
          const Icon = item.icon;
          return (
            <div
              key={idx}
              className="flex items-center gap-3 rounded-2xl border border-white/90 bg-white/95 p-3.5 shadow-card backdrop-blur-sm sm:gap-4 sm:px-5 sm:py-4"
            >
              <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-sky-100 text-primary sm:h-12 sm:w-12">
                <Icon className="h-5 w-5 sm:h-6 sm:w-6" aria-hidden="true" />
              </div>
              <div className="min-w-0 leading-snug">
                <p className="text-sm font-extrabold text-navy sm:text-[15px]">
                  {item.title}
                </p>
                <p className="text-xs font-medium text-muted sm:text-sm">
                  {item.subtitle}
                </p>
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}
