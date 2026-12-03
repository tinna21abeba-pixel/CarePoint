"use client";

import { useState } from "react";
import Image from "next/image";
import { Play } from "lucide-react";
import Button from "@/components/ui/Button";
import Modal from "@/components/ui/Modal";
import { useAuth } from "@/features/auth/AuthProvider";
import { getBookAppointmentTarget } from "@/components/layout/navigation";
import { useLanguage } from "@/lib/i18n/LanguageProvider";
import TrustCard from "./TrustCard";
import FeatureCards from "./FeatureCards";

export default function Hero({
  hasIntroVideo = false,
  hasWaveSvg = false,
  hasHeartbeatSvg = false,
  hasCloudsPng = false,
}) {
  const { role } = useAuth();
  const { t } = useLanguage();
  const [videoOpen, setVideoOpen] = useState(false);

  const bookTarget = getBookAppointmentTarget(role);

  return (
    <section className="relative pb-6">
      <div className="relative overflow-hidden bg-gradient-to-br from-[#F7FAFF] via-[#EEF5FF] to-[#D7E8FF]">
        {hasCloudsPng ? (
          <Image
            src="/images/clouds.png"
            alt=""
            fill
            aria-hidden="true"
            className="pointer-events-none object-cover opacity-60"
          />
        ) : (
          <div
            aria-hidden="true"
            className="pointer-events-none absolute inset-0"
          >
            <div className="absolute -top-24 -left-24 h-80 w-80 rounded-full bg-white/80 blur-3xl" />
            <div className="absolute top-10 left-1/3 h-64 w-96 rounded-full bg-white/55 blur-3xl" />
            <div className="absolute top-12 right-1/4 h-72 w-72 rounded-full bg-sky-100/80 blur-3xl" />
          </div>
        )}

        {hasHeartbeatSvg ? (
          <Image
            src="/images/heartbeat-line.svg"
            alt=""
            width={220}
            height={70}
            aria-hidden="true"
            className="pointer-events-none absolute bottom-16 left-0 z-10 hidden opacity-45 sm:block"
          />
        ) : (
          <svg
            aria-hidden="true"
            viewBox="0 0 260 80"
            fill="none"
            className="pointer-events-none absolute bottom-20 left-0 z-10 hidden h-16 w-52 opacity-40 sm:block"
          >
            <path
              d="M0 44H58L72 20L88 64L104 34L114 44H260"
              stroke="#7DB2F7"
              strokeWidth="2.5"
              strokeLinecap="round"
              strokeLinejoin="round"
            />
          </svg>
        )}

        <div className="relative z-10 mx-auto grid max-w-7xl items-center gap-8 px-4 pt-10 pb-16 sm:px-6 sm:pt-14 sm:pb-20 lg:grid-cols-12 lg:items-end lg:gap-4 lg:px-8 lg:pt-12 lg:pb-10">
          <div className="lg:col-span-6 lg:pb-16">
            <h1 className="text-[2.1rem] font-extrabold leading-[1.08] tracking-tight sm:text-5xl lg:text-[3.35rem] xl:text-[3.8rem]">
              <span className="block text-navy">{t("home.titleLine1")}</span>
              <span className="block bg-gradient-to-r from-navy via-[#144CA8] to-bright bg-clip-text text-transparent">
                {t("home.titleLine2")}
              </span>
              <span className="block text-bright">{t("home.titleLine3")}</span>
            </h1>

            <p className="mt-5 max-w-lg text-base leading-relaxed text-muted sm:text-[17px]">
              {t("home.subtitle")}
            </p>

            <div className="mt-7 flex flex-wrap items-center gap-4 sm:gap-6">
              {bookTarget.visible && (
                <Button
                  href={bookTarget.href}
                  variant="primary"
                  size="lg"
                  rightArrow
                >
                  {t("home.bookCta")}
                </Button>
              )}

              {hasIntroVideo && (
                <button
                  type="button"
                  onClick={() => setVideoOpen(true)}
                  className="inline-flex items-center gap-3 rounded-full py-1 pr-3 text-sm font-bold text-navy transition-colors hover:text-primary cursor-pointer"
                >
                  <span className="inline-flex h-11 w-11 items-center justify-center rounded-full bg-white text-navy shadow-card">
                    <Play
                      className="ml-0.5 h-4 w-4 fill-navy text-navy"
                      aria-hidden="true"
                    />
                  </span>
                  <span>{t("home.watchVideo")}</span>
                </button>
              )}
            </div>
          </div>

          <div className="relative mx-auto w-full max-w-xl lg:col-span-6 lg:max-w-none">
            <div className="relative h-[300px] sm:h-[400px] lg:h-[470px]">
              <div
                aria-hidden="true"
                className="absolute inset-x-10 top-6 bottom-8 rounded-full bg-white/60 blur-3xl"
              />

              <div className="hero-building-mask pointer-events-none absolute -top-4 -right-4 bottom-0 left-8 overflow-hidden sm:left-14 lg:-right-10">
                <Image
                  src="/images/hero-building.jpg"
                  alt="CarePoint General Hospital building"
                  fill
                  sizes="(max-width: 1024px) 90vw, 45vw"
                  className="object-cover object-center opacity-85"
                />
              </div>

              <div className="absolute top-2 right-2 z-20 sm:top-5 sm:right-[24%] lg:right-[26%]">
                <TrustCard />
              </div>

              <div className="relative z-10 h-full w-full">
                <Image
                  src="/images/hero-people.png"
                  alt="Smiling CarePoint doctor speaking with a patient"
                  fill
                  priority
                  sizes="(max-width: 1024px) 100vw, 50vw"
                  className="object-contain object-bottom"
                />
              </div>
            </div>
          </div>
        </div>

        {hasWaveSvg ? (
          <Image
            src="/images/wave-bottom.svg"
            alt=""
            width={1440}
            height={140}
            aria-hidden="true"
            className="pointer-events-none absolute right-0 bottom-0 left-0 z-10 w-full object-cover"
          />
        ) : (
          <svg
            aria-hidden="true"
            viewBox="0 0 1440 160"
            preserveAspectRatio="none"
            className="pointer-events-none absolute right-0 bottom-0 left-0 z-10 h-24 w-full sm:h-32"
          >
            <defs>
              <linearGradient
                id="carepointWaveGrad1"
                x1="0"
                y1="0"
                x2="1"
                y2="0"
              >
                <stop offset="0%" stopColor="#EBF4FF" stopOpacity="0.85" />
                <stop offset="55%" stopColor="#9BC7FF" stopOpacity="0.85" />
                <stop offset="100%" stopColor="#3B8DF9" stopOpacity="0.95" />
              </linearGradient>
              <linearGradient
                id="carepointWaveGrad2"
                x1="0"
                y1="0"
                x2="1"
                y2="0"
              >
                <stop offset="0%" stopColor="#DCEBFF" stopOpacity="0.9" />
                <stop offset="50%" stopColor="#77B3FF" stopOpacity="0.9" />
                <stop offset="100%" stopColor="#1676F3" stopOpacity="1" />
              </linearGradient>
            </defs>
            <path
              d="M0,92 C280,145 580,130 920,76 C1160,38 1320,30 1440,56 L1440,160 L0,160 Z"
              fill="url(#carepointWaveGrad1)"
            />
            <path
              d="M0,118 C320,152 680,132 1040,86 C1230,62 1350,64 1440,84 L1440,160 L0,160 Z"
              fill="url(#carepointWaveGrad2)"
            />
          </svg>
        )}
      </div>

      <FeatureCards />

      {hasIntroVideo && (
        <Modal
          open={videoOpen}
          onClose={() => setVideoOpen(false)}
          title={t("home.videoModalTitle")}
          size="lg"
        >
          <video
            src="/media/intro.mp4"
            controls
            autoPlay
            className="w-full rounded-xl bg-navy"
          />
        </Modal>
      )}
    </section>
  );
}
