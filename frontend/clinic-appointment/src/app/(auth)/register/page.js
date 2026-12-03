import fs from "node:fs";
import path from "node:path";
import AuthShell from "@/features/auth/AuthShell";
import RegisterFormClient from "@/features/auth/RegisterFormClient";

export const metadata = {
  title: "Register | CarePoint Clinic",
};

export default function RegisterPage() {
  const hasAuthSide = fs.existsSync(
    path.join(process.cwd(), "public", "images", "auth-side.jpg")
  );

  return (
    <AuthShell
      hasAuthSide={hasAuthSide}
      titleKey="auth.registerTitle"
      subtitleKey="auth.registerSubtitle"
    >
      <RegisterFormClient />
    </AuthShell>
  );
}
