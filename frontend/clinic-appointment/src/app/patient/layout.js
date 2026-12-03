"use client";

import RoleGuard from "@/features/auth/RoleGuard";
import DashboardShell from "@/components/layout/DashboardShell";

const PATIENT_NAV = [
  { label: "Dashboard", href: "/patient", exact: true },
  { label: "Appointments", href: "/patient/appointments" },
  { label: "Book Appointment", href: "/patient/book" },
  { label: "Visit Notes", href: "/patient/notes" },
  { label: "Dependents", href: "/patient/dependents" },
  { label: "Profile", href: "/patient/profile" },
];

export default function PatientLayout({ children }) {
  return (
    <RoleGuard allowedRoles={["Patient"]}>
      <DashboardShell title="Patient Portal" navItems={PATIENT_NAV}>
        {children}
      </DashboardShell>
    </RoleGuard>
  );
}
