"use client";

import { Suspense, useState } from "react";
import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import Input from "@/components/ui/Input";
import Button from "@/components/ui/Button";
import {
  resolvePostLoginDestination,
  useAuth,
} from "@/features/auth/AuthProvider";
import { useLanguage } from "@/lib/i18n/LanguageProvider";
import { applyApiFieldErrors, loginSchema } from "@/lib/validators";

function LoginFormContent() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const nextParam = searchParams.get("next");
  const { login } = useAuth();
  const { t } = useLanguage();
  const [formError, setFormError] = useState("");

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: "", password: "" },
  });

  const onSubmit = async (values) => {
    setFormError("");
    try {
      const result = await login(values);
      router.replace(resolvePostLoginDestination(result.role, nextParam));
    } catch (err) {
      if (err?.status === 403) {
        setFormError(t("auth.disabledAccountError"));
        return;
      }
      applyApiFieldErrors(err, setError);
      setFormError(err?.message || t("auth.genericLoginError"));
    }
  };

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
      {formError && (
        <div
          role="alert"
          className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-danger"
        >
          {formError}
        </div>
      )}

      <Input
        label={t("auth.emailLabel")}
        type="email"
        autoComplete="email"
        placeholder={t("auth.emailPlaceholder")}
        error={errors.email?.message}
        required
        {...register("email")}
      />

      <Input
        label={t("auth.passwordLabel")}
        type="password"
        autoComplete="current-password"
        placeholder={t("auth.passwordLoginPlaceholder")}
        error={errors.password?.message}
        required
        {...register("password")}
      />

      <Button
        type="submit"
        variant="primary"
        size="lg"
        rightArrow
        loading={isSubmitting}
        className="w-full"
      >
        {t("auth.signInBtn")}
      </Button>

      <div className="pt-2 text-center text-sm text-muted">
        {t("auth.newPatientPrompt")}{" "}
        <Link
          href="/register"
          className="font-semibold text-primary hover:text-bright"
        >
          {t("auth.createAccountLink")}
        </Link>
      </div>
    </form>
  );
}

export default function LoginFormClient() {
  return (
    <Suspense
      fallback={
        <div className="py-8 text-center text-sm text-muted">...</div>
      }
    >
      <LoginFormContent />
    </Suspense>
  );
}
