"use client";

import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import Card from "@/components/ui/Card";
import Input from "@/components/ui/Input";
import Select from "@/components/ui/Select";
import Button from "@/components/ui/Button";
import Skeleton from "@/components/ui/Skeleton";
import ErrorState from "@/components/ui/ErrorState";
import { useToast } from "@/components/ui/Toast";
import { useAuth } from "@/features/auth/AuthProvider";
import { getMyProfile, updateMyProfile } from "@/lib/api/patients";
import { todayInClinic } from "@/lib/time";
import {
  applyApiFieldErrors,
  GENDER_OPTIONS,
  patientProfileSchema,
} from "@/lib/validators";

export default function PatientProfilePage() {
  const queryClient = useQueryClient();
  const toast = useToast();
  const { refreshAuth } = useAuth();
  const [formError, setFormError] = useState("");

  const profileQuery = useQuery({
    queryKey: ["patients", "me"],
    queryFn: getMyProfile,
  });

  const profile = profileQuery.data;

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting, isDirty },
  } = useForm({
    resolver: zodResolver(patientProfileSchema),
    values: profile
      ? {
          fullName: profile.fullName || "",
          phoneNumber: profile.phoneNumber || "",
          dateOfBirth: profile.dateOfBirth || "",
          gender: profile.gender || "",
        }
      : {
          fullName: "",
          phoneNumber: "",
          dateOfBirth: "",
          gender: "",
        },
  });

  const onSubmit = async (values) => {
    setFormError("");
    try {
      await updateMyProfile({
        fullName: values.fullName,
        phoneNumber: values.phoneNumber,
        dateOfBirth: values.dateOfBirth,
        ...(values.gender ? { gender: values.gender } : {}),
      });
      await queryClient.invalidateQueries({ queryKey: ["patients", "me"] });
      await refreshAuth();
      toast.success("Profile updated.");
    } catch (err) {
      applyApiFieldErrors(err, setError);
      setFormError(err?.message || "Unable to update your profile.");
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
          My Profile
        </h1>
        <p className="mt-1 text-sm text-muted">
          Keep your personal and contact information up to date.
        </p>
      </div>

      {profileQuery.isLoading ? (
        <Card padding="lg" className="max-w-2xl rounded-3xl space-y-4">
          <Skeleton className="h-10 w-full" />
          <Skeleton className="h-10 w-full" />
          <Skeleton className="h-10 w-full" />
        </Card>
      ) : profileQuery.isError || !profile ? (
        <ErrorState
          title="Could not load your profile"
          message={profileQuery.error?.message}
          onRetry={() => profileQuery.refetch()}
        />
      ) : (
        <Card padding="lg" className="max-w-2xl rounded-3xl">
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
              label="Email Address"
              type="email"
              value={profile.email || ""}
              disabled
              hint="Email address is read-only."
            />

            <Input
              label="Full Name"
              error={errors.fullName?.message}
              required
              {...register("fullName")}
            />

            <div className="grid gap-4 sm:grid-cols-2">
              <Input
                label="Phone Number"
                type="tel"
                error={errors.phoneNumber?.message}
                required
                {...register("phoneNumber")}
              />
              <Input
                label="Date of Birth"
                type="date"
                max={todayInClinic()}
                error={errors.dateOfBirth?.message}
                required
                {...register("dateOfBirth")}
              />
            </div>

            <Select
              label="Gender"
              error={errors.gender?.message}
              {...register("gender")}
            >
              {GENDER_OPTIONS.map((opt) => (
                <option key={opt.value || "skip"} value={opt.value}>
                  {opt.label}
                </option>
              ))}
            </Select>

            <div className="flex justify-end pt-2">
              <Button
                type="submit"
                variant="primary"
                size="md"
                loading={isSubmitting}
                disabled={!isDirty}
              >
                Save Profile
              </Button>
            </div>
          </form>
        </Card>
      )}
    </div>
  );
}
