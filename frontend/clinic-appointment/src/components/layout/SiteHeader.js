"use client";

import { useEffect, useMemo, useRef, useState } from "react";
import Link from "next/link";
import Image from "next/image";
import { usePathname, useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { Bell, ChevronDown, Menu, Search } from "lucide-react";
import Button from "@/components/ui/Button";
import {
  getRoleHomeRoute,
  getRoleProfileRoute,
  useAuth,
} from "@/features/auth/AuthProvider";
import { getMyNotifications } from "@/lib/api/notifications";
import { formatDateTime, parseUtc } from "@/lib/time";
import { useLanguage } from "@/lib/i18n/LanguageProvider";
import MobileDrawer from "./MobileDrawer";
import { getBookAppointmentTarget, getNavItems } from "./navigation";

const TWENTY_FOUR_HOURS_MS = 24 * 60 * 60 * 1000;

export default function SiteHeader() {
  const pathname = usePathname() || "/";
  const router = useRouter();
  const { user, role, loading, logout } = useAuth();
  const { lang, setLang, t } = useLanguage();

  const [searchText, setSearchText] = useState("");
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [notifOpen, setNotifOpen] = useState(false);
  const [userMenuOpen, setUserMenuOpen] = useState(false);
  const [mountTime] = useState(() => Date.now());

  const notifRef = useRef(null);
  const userMenuRef = useRef(null);

  const isPatient = role === "Patient";

  const notificationsQuery = useQuery({
    queryKey: ["notifications", "me"],
    queryFn: getMyNotifications,
    enabled: isPatient,
  });

  const notifications = useMemo(
    () => notificationsQuery.data || [],
    [notificationsQuery.data]
  );

  const referenceTime = notificationsQuery.dataUpdatedAt || mountTime;

  const hasRecentNotification = useMemo(() => {
    return notifications.some((item) => {
      const created = parseUtc(item.createdAtUtc);
      if (!created) return false;
      const age = referenceTime - created.getTime();
      return age >= 0 && age <= TWENTY_FOUR_HOURS_MS;
    });
  }, [notifications, referenceTime]);

  useEffect(() => {
    const handleOutsideClick = (event) => {
      if (notifRef.current && !notifRef.current.contains(event.target)) {
        setNotifOpen(false);
      }
      if (userMenuRef.current && !userMenuRef.current.contains(event.target)) {
        setUserMenuOpen(false);
      }
    };
    document.addEventListener("mousedown", handleOutsideClick);
    return () => document.removeEventListener("mousedown", handleOutsideClick);
  }, []);

  const navItems = useMemo(() => getNavItems(role), [role]);
  const bookTarget = useMemo(() => getBookAppointmentTarget(role), [role]);

  const handleSearchSubmit = (e) => {
    e.preventDefault();
    const trimmed = searchText.trim();
    setDrawerOpen(false);
    router.push(
      trimmed ? `/doctors?name=${encodeURIComponent(trimmed)}` : "/doctors"
    );
  };

  const handleLogout = async () => {
    setUserMenuOpen(false);
    await logout();
    router.push("/");
  };

  const langSwitcher = (
    <div
      role="group"
      aria-label={t("header.langLabel")}
      className="inline-flex shrink-0 items-center rounded-full border border-blue-100 bg-white/90 p-0.5 text-[11px] font-bold"
    >
      <button
        type="button"
        onClick={() => setLang("en")}
        className={`rounded-full px-2 py-1 transition-colors cursor-pointer ${
          lang === "en"
            ? "bg-primary text-white"
            : "text-navy hover:text-primary"
        }`}
      >
        EN
      </button>
      <button
        type="button"
        onClick={() => setLang("am")}
        className={`rounded-full px-2 py-1 transition-colors cursor-pointer ${
          lang === "am"
            ? "bg-primary text-white"
            : "text-navy hover:text-primary"
        }`}
      >
        አማ
      </button>
    </div>
  );

  return (
    <>
      <header className="fixed top-0 right-0 left-0 z-40 border-b border-blue-100/70 bg-white/80 backdrop-blur-md">
        <div className="mx-auto flex h-20 max-w-7xl items-center justify-between gap-2 px-4 sm:px-6 lg:px-8">
          <Link href="/" className="flex shrink-0 items-center gap-2.5">
            <Image
              src="/images/logo.png"
              alt={t("brand.name")}
              width={40}
              height={40}
              priority
              className="h-9 w-9 shrink-0 xl:h-10 xl:w-10"
            />
            <div className="leading-tight">
              <span className="block text-lg font-extrabold tracking-tight text-navy xl:text-[21px]">
                {t("brand.name")}
              </span>
              <span className="block text-[10px] font-medium text-muted xl:text-[11px]">
                {t("brand.tagline")}
              </span>
            </div>
          </Link>

          <nav
            aria-label="Primary"
            className="hidden items-center gap-0.5 lg:flex xl:gap-1.5"
          >
            {navItems.map((item) => {
              const active = item.match(pathname);
              return (
                <Link
                  key={item.label}
                  href={item.href}
                  className={`rounded-full px-2.5 py-1.5 text-xs transition-colors whitespace-nowrap xl:px-3.5 xl:text-sm ${
                    active
                      ? "bg-primary font-semibold text-white shadow-sm"
                      : "font-medium text-navy hover:text-primary"
                  }`}
                >
                  {t(`header.nav.${item.label}`)}
                </Link>
              );
            })}
          </nav>

          <div className="hidden items-center gap-2 lg:flex">
            <form onSubmit={handleSearchSubmit} className="relative">
              <input
                type="search"
                value={searchText}
                onChange={(e) => setSearchText(e.target.value)}
                placeholder={t("header.searchPlaceholder")}
                aria-label={t("header.searchLabel")}
                className="w-24 rounded-full border border-blue-100/90 bg-white/85 py-1.5 pr-8 pl-3 text-xs text-navy shadow-xs transition-all placeholder:text-slate-400 focus:w-32 xl:w-36 xl:py-2 xl:pr-9 xl:pl-4 xl:text-sm xl:focus:w-44"
              />
              <button
                type="submit"
                aria-label={t("header.searchLabel")}
                className="absolute top-1/2 right-2.5 -translate-y-1/2 text-navy hover:text-primary cursor-pointer"
              >
                <Search className="h-3.5 w-3.5 xl:h-4 xl:w-4" aria-hidden="true" />
              </button>
            </form>

            {langSwitcher}

            {isPatient && (
              <div ref={notifRef} className="relative">
                <button
                  type="button"
                  onClick={() => setNotifOpen((prev) => !prev)}
                  aria-label={t("header.notifications")}
                  aria-expanded={notifOpen}
                  className="relative inline-flex h-9 w-9 items-center justify-center rounded-full bg-sky-100/90 text-navy transition-colors hover:bg-sky-100 cursor-pointer xl:h-10 xl:w-10"
                >
                  <Bell className="h-4 w-4" aria-hidden="true" />
                  {hasRecentNotification && (
                    <span
                      aria-label={t("header.notifications")}
                      className="absolute top-2 right-2 h-2 w-2 rounded-full bg-danger ring-2 ring-white"
                    />
                  )}
                </button>

                {notifOpen && (
                  <div className="absolute right-0 mt-2 w-80 rounded-2xl border border-blue-100 bg-white p-3 shadow-card">
                    <div className="flex items-center justify-between border-b border-blue-50 pb-2">
                      <p className="text-sm font-bold text-navy">
                        {t("header.notifications")}
                      </p>
                      <span className="text-xs text-muted">
                        {t("header.notificationsTotal", {
                          count: notifications.length,
                        })}
                      </span>
                    </div>
                    <div className="mt-2 max-h-72 space-y-2 overflow-y-auto">
                      {notificationsQuery.isLoading ? (
                        <p className="py-4 text-center text-xs text-muted">
                          {t("header.notificationsLoading")}
                        </p>
                      ) : notifications.length === 0 ? (
                        <p className="py-4 text-center text-xs text-muted">
                          {t("header.notificationsEmpty")}
                        </p>
                      ) : (
                        notifications.slice(0, 6).map((item) => (
                          <div
                            key={item.notificationId}
                            className="rounded-xl bg-sky-50/70 p-2.5 text-xs"
                          >
                            <p className="font-medium text-navy">
                              {item.message}
                            </p>
                            <p className="mt-1 text-[11px] text-muted">
                              {formatDateTime(item.createdAtUtc)}
                            </p>
                          </div>
                        ))
                      )}
                    </div>
                  </div>
                )}
              </div>
            )}

            {!loading && user ? (
              <div ref={userMenuRef} className="relative">
                <button
                  type="button"
                  onClick={() => setUserMenuOpen((prev) => !prev)}
                  aria-expanded={userMenuOpen}
                  className="inline-flex items-center gap-1.5 rounded-full border border-blue-100 bg-white px-2.5 py-1.5 text-xs font-semibold text-navy shadow-xs hover:bg-sky-50 cursor-pointer xl:text-sm"
                >
                  <span className="inline-flex h-6 w-6 items-center justify-center rounded-full bg-sky-100 text-xs font-bold text-primary">
                    {user.fullName?.charAt(0)?.toUpperCase() || "U"}
                  </span>
                  <span className="max-w-[90px] truncate xl:max-w-[110px]">
                    {user.fullName}
                  </span>
                  <ChevronDown
                    className="h-3.5 w-3.5 text-muted"
                    aria-hidden="true"
                  />
                </button>

                {userMenuOpen && (
                  <div className="absolute right-0 mt-2 w-48 rounded-2xl border border-blue-100 bg-white p-1.5 shadow-card">
                    <Link
                      href={getRoleHomeRoute(role)}
                      onClick={() => setUserMenuOpen(false)}
                      className="block rounded-xl px-3 py-2 text-sm font-medium text-navy hover:bg-sky-50"
                    >
                      {t("header.dashboard")}
                    </Link>
                    <Link
                      href={getRoleProfileRoute(role)}
                      onClick={() => setUserMenuOpen(false)}
                      className="block rounded-xl px-3 py-2 text-sm font-medium text-navy hover:bg-sky-50"
                    >
                      {t("header.profile")}
                    </Link>
                    <button
                      type="button"
                      onClick={handleLogout}
                      className="block w-full rounded-xl px-3 py-2 text-left text-sm font-medium text-danger hover:bg-red-50 cursor-pointer"
                    >
                      {t("header.logout")}
                    </button>
                  </div>
                )}
              </div>
            ) : (
              !loading && (
                <div className="flex items-center gap-1">
                  <Button href="/login" variant="ghost" size="sm">
                    {t("header.login")}
                  </Button>
                  <Button href="/register" variant="secondary" size="sm">
                    {t("header.register")}
                  </Button>
                </div>
              )
            )}

            {bookTarget.visible && (
              <Button
                href={bookTarget.href}
                variant="primary"
                size="sm"
                rightArrow
                className="whitespace-nowrap xl:px-5 xl:py-2.5 xl:text-sm"
              >
                {t("header.bookAppointment")}
              </Button>
            )}
          </div>

          <div className="flex items-center gap-2 lg:hidden">
            {langSwitcher}
            {isPatient && (
              <Link
                href="/patient"
                aria-label={t("header.notifications")}
                className="relative inline-flex h-9 w-9 items-center justify-center rounded-full bg-sky-100/90 text-navy"
              >
                <Bell className="h-4 w-4" aria-hidden="true" />
                {hasRecentNotification && (
                  <span className="absolute top-2 right-2 h-2 w-2 rounded-full bg-danger ring-2 ring-white" />
                )}
              </Link>
            )}
            <button
              type="button"
              onClick={() => setDrawerOpen(true)}
              aria-label={t("header.openMenu")}
              className="inline-flex h-9 w-9 items-center justify-center rounded-full border border-blue-100 bg-white text-navy shadow-xs hover:bg-sky-50 cursor-pointer"
            >
              <Menu className="h-5 w-5" aria-hidden="true" />
            </button>
          </div>
        </div>
      </header>

      <MobileDrawer
        open={drawerOpen}
        onClose={() => setDrawerOpen(false)}
        pathname={pathname}
        navItems={navItems}
        searchText={searchText}
        onSearchTextChange={setSearchText}
        onSearchSubmit={handleSearchSubmit}
        user={user}
        role={role}
        bookTarget={bookTarget}
        onLogout={handleLogout}
      />
    </>
  );
}
