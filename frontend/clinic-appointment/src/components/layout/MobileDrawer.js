"use client";

import { useEffect } from "react";
import Link from "next/link";
import Image from "next/image";
import { Search, X } from "lucide-react";
import Button from "@/components/ui/Button";
import {
  getRoleHomeRoute,
  getRoleProfileRoute,
} from "@/features/auth/AuthProvider";
import { useLanguage } from "@/lib/i18n/LanguageProvider";

export default function MobileDrawer({
  open,
  onClose,
  pathname,
  navItems,
  searchText,
  onSearchTextChange,
  onSearchSubmit,
  user,
  role,
  bookTarget,
  onLogout,
}) {
  const { t } = useLanguage();

  useEffect(() => {
    if (!open) return;
    const prevOverflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";

    const handleKey = (e) => {
      if (e.key === "Escape") onClose();
    };
    document.addEventListener("keydown", handleKey);
    return () => {
      document.body.style.overflow = prevOverflow;
      document.removeEventListener("keydown", handleKey);
    };
  }, [open, onClose]);

  if (!open) return null;

  return (
    <div
      className="fixed inset-0 z-50 flex justify-end bg-navy/40 backdrop-blur-xs lg:hidden"
      onMouseDown={(e) => {
        if (e.target === e.currentTarget) onClose();
      }}
    >
      <aside
        role="dialog"
        aria-modal="true"
        aria-label="Mobile navigation"
        className="flex h-full w-full max-w-xs flex-col overflow-y-auto bg-white p-5 shadow-2xl"
      >
        <div className="flex items-center justify-between border-b border-blue-100 pb-4">
          <Link
            href="/"
            onClick={onClose}
            className="flex items-center gap-2.5"
          >
            <Image
              src="/images/logo.png"
              alt={t("brand.name")}
              width={36}
              height={36}
              className="h-9 w-9 shrink-0"
            />
            <div className="leading-tight">
              <span className="block text-lg font-extrabold tracking-tight text-navy">
                {t("brand.name")}
              </span>
              <span className="block text-[11px] font-medium text-muted">
                {t("brand.tagline")}
              </span>
            </div>
          </Link>
          <button
            type="button"
            onClick={onClose}
            aria-label={t("header.closeMenu")}
            className="inline-flex h-9 w-9 items-center justify-center rounded-full text-navy hover:bg-sky-50 cursor-pointer"
          >
            <X className="h-5 w-5" aria-hidden="true" />
          </button>
        </div>

        <form onSubmit={onSearchSubmit} className="mt-4">
          <div className="relative">
            <input
              type="search"
              value={searchText}
              onChange={(e) => onSearchTextChange(e.target.value)}
              placeholder={t("header.mobileSearchPlaceholder")}
              aria-label={t("header.searchLabel")}
              className="w-full rounded-full border border-blue-100 bg-sky-50/60 py-2.5 pr-10 pl-4 text-sm text-navy placeholder:text-slate-400"
            />
            <button
              type="submit"
              aria-label={t("header.searchLabel")}
              className="absolute top-1/2 right-3 -translate-y-1/2 text-navy hover:text-primary cursor-pointer"
            >
              <Search className="h-4 w-4" aria-hidden="true" />
            </button>
          </div>
        </form>

        <nav aria-label="Mobile primary" className="mt-5 flex flex-col gap-1">
          {navItems.map((item) => {
            const active = item.match(pathname);
            return (
              <Link
                key={item.label}
                href={item.href}
                onClick={onClose}
                className={`rounded-full px-4 py-2.5 text-sm transition-colors ${
                  active
                    ? "bg-primary font-semibold text-white"
                    : "font-medium text-navy hover:bg-sky-50 hover:text-primary"
                }`}
              >
                {t(`header.nav.${item.label}`)}
              </Link>
            );
          })}
        </nav>

        <div className="mt-auto space-y-3 border-t border-blue-100 pt-5">
          {bookTarget.visible && (
            <Button
              href={bookTarget.href}
              variant="primary"
              size="md"
              rightArrow
              className="w-full"
              onClick={onClose}
            >
              {t("header.bookAppointment")}
            </Button>
          )}

          {user ? (
            <div className="space-y-2 rounded-2xl bg-sky-50 p-3.5">
              <p className="truncate text-sm font-bold text-navy">
                {user.fullName}
              </p>
              <p className="text-xs text-muted">{role}</p>
              <div className="flex flex-col gap-1 pt-1">
                <Link
                  href={getRoleHomeRoute(role)}
                  onClick={onClose}
                  className="rounded-lg px-2 py-1.5 text-sm font-medium text-navy hover:bg-white"
                >
                  {t("header.dashboard")}
                </Link>
                <Link
                  href={getRoleProfileRoute(role)}
                  onClick={onClose}
                  className="rounded-lg px-2 py-1.5 text-sm font-medium text-navy hover:bg-white"
                >
                  {t("header.profile")}
                </Link>
                <button
                  type="button"
                  onClick={() => {
                    onClose();
                    onLogout();
                  }}
                  className="rounded-lg px-2 py-1.5 text-left text-sm font-medium text-danger hover:bg-white cursor-pointer"
                >
                  {t("header.logout")}
                </button>
              </div>
            </div>
          ) : (
            <div className="grid grid-cols-2 gap-2.5">
              <Button
                href="/login"
                variant="secondary"
                size="md"
                onClick={onClose}
              >
                {t("header.login")}
              </Button>
              <Button
                href="/register"
                variant="ghost"
                size="md"
                className="border border-blue-100"
                onClick={onClose}
              >
                {t("header.register")}
              </Button>
            </div>
          )}
        </div>
      </aside>
    </div>
  );
}
