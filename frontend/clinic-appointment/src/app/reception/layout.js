"use client";

import RoleGuard from "@/features/auth/RoleGuard";
import DashboardShell from "@/components/layout/DashboardShell";

const RECEPTION_NAV = [
  { label: "Today's Desk", href: "/reception", exact: true },
  { label: "Walk-in Patient", href: "/reception/walk-in" },
  { label: "Book Appointment", href: "/reception/book" },
];

export default function ReceptionLayout({ children }) {
  return (
    <RoleGuard allowedRoles={["Receptionist"]}>
      <DashboardShell title="Reception Desk" navItems={RECEPTION_NAV}>
        {children}
      </DashboardShell>
    </RoleGuard>
  );
}
