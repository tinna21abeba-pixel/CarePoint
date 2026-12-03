"use client";

import RoleGuard from "@/features/auth/RoleGuard";
import DashboardShell from "@/components/layout/DashboardShell";

const ADMIN_NAV = [
  { label: "Dashboard & Reports", href: "/admin", exact: true },
  { label: "Doctors", href: "/admin/doctors" },
  { label: "Specialties", href: "/admin/specialties" },
  { label: "Staff", href: "/admin/staff" },
  { label: "Schedules", href: "/admin/schedules" },
  { label: "Audit Logs", href: "/admin/audit-logs" },
];

export default function AdminLayout({ children }) {
  return (
    <RoleGuard allowedRoles={["Admin"]}>
      <DashboardShell
        title="Admin Portal"
        navItems={ADMIN_NAV}
        mobileMode="drawer"
      >
        {children}
      </DashboardShell>
    </RoleGuard>
  );
}
