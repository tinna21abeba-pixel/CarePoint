"use client";

import RoleGuard from "@/features/auth/RoleGuard";
import DashboardShell from "@/components/layout/DashboardShell";

const DOCTOR_NAV = [
  { label: "Agenda", href: "/doctor", exact: true },
  { label: "Schedule & Days Off", href: "/doctor/schedule" },
  { label: "Profile", href: "/doctor/profile" },
];

export default function DoctorLayout({ children }) {
  return (
    <RoleGuard allowedRoles={["Doctor"]}>
      <DashboardShell title="Doctor Portal" navItems={DOCTOR_NAV}>
        {children}
      </DashboardShell>
    </RoleGuard>
  );
}
