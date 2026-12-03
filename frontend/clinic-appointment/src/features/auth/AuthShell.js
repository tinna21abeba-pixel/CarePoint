"use client";

import Image from "next/image";
import Link from "next/link";
import { useLanguage } from "@/lib/i18n/LanguageProvider";

export default function AuthShell({
  hasAuthSide = false,
  titleKey,
  subtitleKey,
  children,
}) {
  const { t } = useLanguage();

  return (
    <main className="flex min-h-[calc(100vh-5rem)] items-center justify-center px-4 py-10 sm:px-6">
      <div
        className={`w-full ${
          hasAuthSide
            ? "max-w-5xl grid items-stretch gap-8 lg:grid-cols-12"
            : "max-w-md"
        }`}
      >
        {hasAuthSide && (
          <div className="relative hidden overflow-hidden rounded-3xl shadow-card lg:col-span-5 lg:block">
            <Image
              src="/images/auth-side.jpg"
              alt="CarePoint Clinic reception and care team"
              fill
              priority
              sizes="420px"
              className="object-cover"
            />
          </div>
        )}

        <div
          className={`${
            hasAuthSide ? "lg:col-span-7" : ""
          } rounded-3xl border border-blue-100/80 bg-white p-6 shadow-card sm:p-8`}
        >
          <div className="mb-6 flex flex-col items-center text-center">
            <Link href="/" className="inline-flex items-center gap-2.5">
              <Image
                src="/images/logo-mark.png"
                alt={t("brand.name")}
                width={44}
                height={44}
                priority
                className="h-11 w-11"
              />
              <div className="text-left leading-tight">
                <span className="block text-xl font-extrabold tracking-tight text-navy">
                  {t("brand.name")}
                </span>
                <span className="block text-[11px] font-medium text-muted">
                  {t("brand.tagline")}
                </span>
              </div>
            </Link>
            <h1 className="mt-5 text-2xl font-extrabold tracking-tight text-navy">
              {t(titleKey)}
            </h1>
            {subtitleKey && (
              <p className="mt-1.5 text-sm text-muted">{t(subtitleKey)}</p>
            )}
          </div>
          {children}
        </div>
      </div>
    </main>
  );
}
