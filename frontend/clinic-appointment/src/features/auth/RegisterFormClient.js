"use client";

import { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import Input from "@/components/ui/Input";
import Select from "@/components/ui/Select";
import Button from "@/components/ui/Button";
import { useToast } from "@/components/ui/Toast";
import { useAuth } from "@/features/auth/AuthProvider";
import { useLanguage } from "@/lib/i18n/LanguageProvider";
import { todayInClinic } from "@/lib/time";
import {
  applyApiFieldErrors,
  GENDER_OPTIONS,
  registerSchema,
} from "@/lib/validators";

export default function RegisterFormClient() {
  const router = useRouter();
  const toast = useToast();
  const { register: registerAccount } = useAuth();
  const { t } = useLanguage();
  const [formError, setFormError] = useState("");
  const maxBirthDate = todayInClinic();

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm({
    resolver: zodResolver(registerSchema),
    defaultValues: {
      fullName: "",
      email: "",
      phoneNumber: "",
      dateOfBirth: "",
      gender: "",
      password: "",
      confirmPassword: "",
    },
  });

  const onSubmit = async (values) => {
    setFormError("");
    try {
      await registerAccount({
        fullName: values.fullName,
        email: values.email,
        phoneNumber: values.phoneNumber,
        dateOfBirth: values.dateOfBirth,
        ...(values.gender ? { gender: values.gender } : {}),
        password: values.password,
      });
      toast.success(t("auth.registerSuccessToast"));
      router.replace("/patient");
    } catch (err) {
      applyApiFieldErrors(err, setError);
      setFormError(err?.message || t("auth.genericRegisterError"));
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
        label={t("auth.fullNameLabel")}
        autoComplete="name"
        placeholder={t("auth.fullNamePlaceholder")}
        error={errors.fullName?.message}
        required
        {...register("fullName")}
      />

      <div className="grid gap-4 sm:grid-cols-2">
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
          label={t("auth.phoneLabel")}
          type="tel"
          autoComplete="tel"
          placeholder={t("auth.phonePlaceholder")}
          error={errors.phoneNumber?.message}
          required
          {...register("phoneNumber")}
        />
      </div>

      <div className="grid gap-4 sm:grid-cols-2">
        <Input
          label={t("auth.dobLabel")}
          type="date"
          max={maxBirthDate}
          error={errors.dateOfBirth?.message}
          required
          {...register("dateOfBirth")}
        />
        <Select
          label={t("auth.genderLabel")}
          error={errors.gender?.message}
          {...register("gender")}
        >
          {GENDER_OPTIONS.map((opt) => (
            <option key={opt.value || "skip"} value={opt.value}>
              {opt.label}
            </option>
          ))}
        </Select>
      </div>

      <Input
        label={t("auth.passwordLabel")}
        type="password"
        autoComplete="new-password"
        placeholder={t("auth.passwordCreatePlaceholder")}
        hint={t("auth.passwordHint")}
        error={errors.password?.message}
        required
        {...register("password")}
      />

      <Input
        label={t("auth.confirmPasswordLabel")}
        type="password"
        autoComplete="new-password"
        placeholder={t("auth.confirmPasswordPlaceholder")}
        error={errors.confirmPassword?.message}
        required
        {...register("confirmPassword")}
      />

      <Button
        type="submit"
        variant="primary"
        size="lg"
        rightArrow
        loading={isSubmitting}
        className="w-full"
      >
        {t("auth.createAccountBtn")}
      </Button>

      <div className="pt-2 text-center text-sm text-muted">
        {t("auth.alreadyHaveAccount")}{" "}
        <Link
          href="/login"
          className="font-semibold text-primary hover:text-bright"
        >
          {t("auth.signInLink")}
        </Link>
      </div>
    </form>
  );
}
