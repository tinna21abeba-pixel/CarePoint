import fs from "node:fs";
import path from "node:path";
import AuthShell from "@/features/auth/AuthShell";
import LoginFormClient from "@/features/auth/LoginFormClient";

export const metadata = {
  title: "Login | CarePoint Clinic",
};

export default function LoginPage() {
  const hasAuthSide = fs.existsSync(
    path.join(process.cwd(), "public", "images", "auth-side.jpg")
  );

  return (
    <AuthShell
      hasAuthSide={hasAuthSide}
      titleKey="auth.loginTitle"
      subtitleKey="auth.loginSubtitle"
    >
      <LoginFormClient />
    </AuthShell>
  );
}
