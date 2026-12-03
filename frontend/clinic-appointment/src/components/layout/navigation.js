import { getRoleHomeRoute } from "@/features/auth/AuthProvider";

export function getAppointmentsHref(role) {
  return role ? getRoleHomeRoute(role) : "/login?next=/patient/appointments";
}

export function getBookAppointmentTarget(role, doctorId) {
  if (role === "Doctor" || role === "Admin") {
    return { visible: false, href: "" };
  }

  const query = doctorId ? `?doctorId=${encodeURIComponent(doctorId)}` : "";

  if (role === "Patient") {
    return { visible: true, href: `/patient/book${query}` };
  }

  if (role === "Receptionist") {
    return { visible: true, href: `/reception/book${query}` };
  }

  return {
    visible: true,
    href: `/login?next=${encodeURIComponent(`/patient/book${query}`)}`,
  };
}

export function getNavItems(role) {
  return [
    {
      label: "Home",
      href: "/",
      match: (pathname) => pathname === "/",
    },
    {
      label: "About",
      href: "/about",
      match: (pathname) => pathname.startsWith("/about"),
    },
    {
      label: "Services",
      href: "/services",
      match: (pathname) => pathname.startsWith("/services"),
    },
    {
      label: "Doctors",
      href: "/doctors",
      match: (pathname) => pathname.startsWith("/doctors"),
    },
    {
      label: "Appointments",
      href: getAppointmentsHref(role),
      match: (pathname) =>
        pathname.startsWith("/patient") ||
        pathname.startsWith("/doctor") ||
        pathname.startsWith("/reception") ||
        pathname.startsWith("/admin"),
    },
    {
      label: "Contact",
      href: "/contact",
      match: (pathname) => pathname.startsWith("/contact"),
    },
  ];
}
