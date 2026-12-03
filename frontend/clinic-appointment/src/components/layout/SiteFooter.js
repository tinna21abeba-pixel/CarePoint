"use client";

import Link from "next/link";
import Image from "next/image";
import { useAuth } from "@/features/auth/AuthProvider";
import { useLanguage } from "@/lib/i18n/LanguageProvider";
import { getNavItems } from "./navigation";

export default function SiteFooter() {
  const { role } = useAuth();
  const { t } = useLanguage();
  const navItems = getNavItems(role);

  return (
    <footer className="border-t border-blue-100 bg-white/85 backdrop-blur-sm">
      <div className="mx-auto max-w-7xl px-4 py-12 sm:px-6 lg:px-8">
        <div className="grid gap-10 md:grid-cols-3">
          <div className="space-y-3">
            <Link href="/" className="inline-flex items-center gap-2.5">
              <Image
                src="/images/logo.png"
                alt={t("brand.name")}
                width={38}
                height={38}
                className="h-9 w-9 shrink-0"
              />
              <div className="leading-tight">
                <span className="block text-xl font-extrabold tracking-tight text-navy">
                  {t("brand.name")}
                </span>
                <span className="block text-[11px] font-medium text-muted">
                  {t("brand.tagline")}
                </span>
              </div>
            </Link>
            <p className="max-w-xs text-sm leading-relaxed text-muted">
              {t("brand.footerBlurb")}
            </p>
          </div>

          <div>
            <h3 className="text-sm font-bold text-navy">
              {t("footer.navigationHeading")}
            </h3>
            <ul className="mt-3 grid grid-cols-2 gap-x-6 gap-y-2 text-sm">
              {navItems.map((item) => (
                <li key={item.label}>
                  <Link
                    href={item.href}
                    className="font-medium text-muted transition-colors hover:text-primary"
                  >
                    {t(`header.nav.${item.label}`)}
                  </Link>
                </li>
              ))}
            </ul>
          </div>

          <div>
            <h3 className="text-sm font-bold text-navy">
              {t("footer.contactHeading")}
            </h3>
            <ul className="mt-3 space-y-2 text-sm text-muted">
              <li>{t("footer.address")}</li>
              <li>{t("footer.phone")}</li>
              <li>{t("footer.email")}</li>
              <li>{t("footer.hours")}</li>
            </ul>
          </div>
        </div>

        <div className="mt-10 flex flex-col items-center justify-between gap-2 border-t border-blue-100 pt-6 text-xs text-muted sm:flex-row">
          <p>
            &copy; {new Date().getFullYear()} {t("brand.copyright")}
          </p>
          <p>{t("brand.footerMotif")}</p>
        </div>
      </div>
    </footer>
  );
}
