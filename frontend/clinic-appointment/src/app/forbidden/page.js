"use client";

import Image from "next/image";
import { ShieldAlert } from "lucide-react";
import Button from "@/components/ui/Button";
import { getRoleHomeRoute, useAuth } from "@/features/auth/AuthProvider";

export default function ForbiddenPage() {
  const { user, role } = useAuth();
  const homeHref = user ? getRoleHomeRoute(role) : "/login";

  return (
    <main className="flex min-h-[calc(100vh-5rem)] items-center justify-center px-4 py-12">
      <div className="w-full max-w-md rounded-3xl border border-blue-100 bg-white p-8 text-center shadow-card">
        <div className="mx-auto flex h-14 w-14 items-center justify-center rounded-2xl bg-red-50 text-danger">
          <ShieldAlert className="h-7 w-7" aria-hidden="true" />
        </div>
        <div className="mt-4 flex justify-center">
          <Image
            src="/images/logo-mark.png"
            alt="CarePoint"
            width={28}
            height={28}
            className="h-7 w-7 opacity-80"
          />
        </div>
        <h1 className="mt-3 text-2xl font-extrabold text-navy">
          Access denied
        </h1>
        <p className="mt-2 text-sm text-muted">
          You do not have permission to view this section with your current
          account.
        </p>
        <div className="mt-6 flex flex-wrap justify-center gap-3">
          <Button href={homeHref} variant="primary" size="md" rightArrow>
            {user ? "Go to my dashboard" : "Sign in"}
          </Button>
          <Button href="/" variant="secondary" size="md">
            Back to Home
          </Button>
        </div>
      </div>
    </main>
  );
}
