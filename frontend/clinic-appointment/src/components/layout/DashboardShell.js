"use client";

import { useState } from "react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { Menu, X } from "lucide-react";
import Pill from "@/components/ui/Pill";

export default function DashboardShell({
  title,
  navItems,
  mobileMode = "tabs",
  children,
}) {
  const pathname = usePathname() || "/";
  const [drawerOpen, setDrawerOpen] = useState(false);

  const isActive = (item) =>
    item.exact ? pathname === item.href : pathname.startsWith(item.href);

  return (
    <div className="flex flex-1 flex-col">
      <div className="border-b border-blue-100/80 bg-white/70 backdrop-blur-sm lg:hidden">
        <div className="mx-auto flex max-w-7xl items-center justify-between gap-3 px-4 py-2.5 sm:px-6">
          <div className="flex items-center gap-2.5">
            {mobileMode === "drawer" && (
              <button
                type="button"
                onClick={() => setDrawerOpen(true)}
                aria-label="Open navigation drawer"
                className="inline-flex h-9 w-9 items-center justify-center rounded-full border border-blue-100 bg-white text-navy hover:bg-sky-50 cursor-pointer"
              >
                <Menu className="h-4 w-4" aria-hidden="true" />
              </button>
            )}
            <Pill variant="soft">{title}</Pill>
          </div>
        </div>

        {mobileMode === "tabs" && (
          <nav
            aria-label={`${title} mobile navigation`}
            className="flex gap-1.5 overflow-x-auto border-t border-blue-50 px-4 py-2.5"
          >
            {navItems.map((item) => {
              const active = isActive(item);
              return (
                <Link
                  key={item.href}
                  href={item.href}
                  className={`shrink-0 rounded-full px-3.5 py-1.5 text-xs font-semibold transition-colors ${
                    active
                      ? "bg-primary text-white shadow-xs"
                      : "bg-sky-50 text-navy hover:bg-sky-100"
                  }`}
                >
                  {item.label}
                </Link>
              );
            })}
          </nav>
        )}
      </div>

      {mobileMode === "drawer" && drawerOpen && (
        <div
          className="fixed inset-0 z-50 flex bg-navy/40 backdrop-blur-xs lg:hidden"
          onMouseDown={(e) => {
            if (e.target === e.currentTarget) setDrawerOpen(false);
          }}
        >
          <aside
            role="dialog"
            aria-modal="true"
            aria-label={`${title} drawer`}
            className="flex h-full w-72 flex-col bg-white p-5 shadow-2xl"
          >
            <div className="flex items-center justify-between border-b border-blue-100 pb-3">
              <span className="text-sm font-bold uppercase tracking-wider text-navy">
                {title}
              </span>
              <button
                type="button"
                onClick={() => setDrawerOpen(false)}
                aria-label="Close drawer"
                className="inline-flex h-8 w-8 items-center justify-center rounded-full text-navy hover:bg-sky-50 cursor-pointer"
              >
                <X className="h-4 w-4" aria-hidden="true" />
              </button>
            </div>
            <nav className="mt-4 flex-1 space-y-1">
              {navItems.map((item) => {
                const active = isActive(item);
                return (
                  <Link
                    key={item.href}
                    href={item.href}
                    onClick={() => setDrawerOpen(false)}
                    className={`block rounded-full px-4 py-2.5 text-sm transition-colors ${
                      active
                        ? "bg-primary font-semibold text-white"
                        : "font-medium text-navy hover:bg-sky-50"
                    }`}
                  >
                    {item.label}
                  </Link>
                );
              })}
            </nav>
          </aside>
        </div>
      )}

      <div className="mx-auto flex w-full max-w-7xl flex-1 gap-6 px-4 py-6 sm:px-6 lg:px-8 lg:py-8">
        <aside className="hidden w-60 shrink-0 lg:block">
          <div className="sticky top-24 rounded-3xl border border-blue-100/80 bg-white/95 p-4 shadow-card">
            <p className="px-3 pb-2 text-xs font-bold uppercase tracking-wider text-muted">
              {title}
            </p>
            <nav aria-label={`${title} sidebar`} className="space-y-1">
              {navItems.map((item) => {
                const active = isActive(item);
                return (
                  <Link
                    key={item.href}
                    href={item.href}
                    className={`block rounded-full px-4 py-2.5 text-sm transition-colors ${
                      active
                        ? "bg-primary font-semibold text-white shadow-xs"
                        : "font-medium text-navy hover:bg-sky-50 hover:text-primary"
                    }`}
                  >
                    {item.label}
                  </Link>
                );
              })}
            </nav>
          </div>
        </aside>

        <main className="min-w-0 flex-1">{children}</main>
      </div>
    </div>
  );
}
