"use client";

import { useEffect } from "react";
import { usePathname, useRouter } from "next/navigation";
import Spinner from "@/components/ui/Spinner";
import { useAuth } from "./AuthProvider";

export default function RoleGuard({ allowedRoles, children }) {
  const { user, role, loading } = useAuth();
  const router = useRouter();
  const pathname = usePathname() || "/";

  const isAuthorized = Boolean(!loading && user && allowedRoles.includes(role));

  useEffect(() => {
    if (loading) return;

    if (!user) {
      const search =
        typeof window !== "undefined" ? window.location.search : "";
      router.replace(`/login?next=${encodeURIComponent(`${pathname}${search}`)}`);
      return;
    }

    if (!allowedRoles.includes(role)) {
      router.replace("/forbidden");
    }
  }, [loading, user, role, allowedRoles, router, pathname]);

  if (loading || !isAuthorized) {
    return (
      <div className="flex min-h-[60vh] flex-col items-center justify-center gap-3 px-4">
        <Spinner size="lg" label="Checking access" />
        <p className="text-sm font-medium text-muted">
          Verifying your session...
        </p>
      </div>
    );
  }

  return children;
}
