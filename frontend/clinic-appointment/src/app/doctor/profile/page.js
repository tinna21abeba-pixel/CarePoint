"use client";

import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Controller, useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import Card from "@/components/ui/Card";
import Input from "@/components/ui/Input";
import Textarea from "@/components/ui/Textarea";
import Button from "@/components/ui/Button";
import Pill from "@/components/ui/Pill";
import Skeleton from "@/components/ui/Skeleton";
import ErrorState from "@/components/ui/ErrorState";
import DoctorPhotoField from "@/components/ui/DoctorPhotoField";
import { useToast } from "@/components/ui/Toast";
import { useAuth } from "@/features/auth/AuthProvider";
import { getDoctorById, updateDoctor } from "@/lib/api/doctors";
import { applyApiFieldErrors, doctorProfileSchema } from "@/lib/validators";

export default function DoctorProfilePage() {
  const queryClient = useQueryClient();
  const toast = useToast();
  const { doctorId, refreshAuth } = useAuth();
  const [formError, setFormError] = useState("");

  const doctorQuery = useQuery({
    queryKey: ["doctors", "detail", doctorId],
    queryFn: () => getDoctorById(doctorId),
    enabled: Boolean(doctorId),
  });

  const doctor = doctorQuery.data;

  const {
    register,
    control,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting, isDirty },
  } = useForm({
    resolver: zodResolver(doctorProfileSchema),
    values: doctor
      ? {
          fullName: doctor.fullName || "",
          phoneNumber: doctor.phoneNumber || "",
          bio: doctor.bio || "",
          photoUrl: doctor.photoUrl || "",
        }
      : {
          fullName: "",
          phoneNumber: "",
          bio: "",
          photoUrl: "",
        },
  });

  const onSubmit = async (values) => {
    if (!doctorId) return;
    setFormError("");
    try {
      await updateDoctor(doctorId, {
        fullName: values.fullName,
        ...(values.phoneNumber ? { phoneNumber: values.phoneNumber } : {}),
        ...(values.bio ? { bio: values.bio } : {}),
        ...(values.photoUrl ? { photoUrl: values.photoUrl } : {}),
      });
      await queryClient.invalidateQueries({
        queryKey: ["doctors", "detail", doctorId],
      });
      await refreshAuth();
      toast.success("Doctor profile updated.");
    } catch (err) {
      applyApiFieldErrors(err, setError);
      setFormError(err?.message || "Unable to update profile.");
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
          My Doctor Profile
        </h1>
        <p className="mt-1 text-sm text-muted">
          Update your contact phone, public biography, and profile photo.
        </p>
      </div>

      {doctorQuery.isLoading ? (
        <Skeleton className="h-72 max-w-2xl rounded-3xl" />
      ) : doctorQuery.isError || !doctor ? (
        <ErrorState
          title="Could not load doctor profile"
          message={doctorQuery.error?.message}
          onRetry={() => doctorQuery.refetch()}
        />
      ) : (
        <Card padding="lg" className="max-w-2xl rounded-3xl">
          <div className="mb-5 flex flex-wrap items-center gap-2">
            <Pill variant="soft">{doctor.specialtyName}</Pill>
            {doctor.email && (
              <span className="text-xs font-medium text-muted">
                {doctor.email}
              </span>
            )}
          </div>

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
              label="Full Name"
              error={errors.fullName?.message}
              required
              {...register("fullName")}
            />

            <Input
              label="Phone Number"
              type="tel"
              placeholder="+251 91 000 0000"
              error={errors.phoneNumber?.message}
              {...register("phoneNumber")}
            />

            <Controller
              name="photoUrl"
              control={control}
              render={({ field }) => (
                <DoctorPhotoField
                  label="Profile Photo"
                  value={field.value || ""}
                  onChange={field.onChange}
                  error={errors.photoUrl?.message}
                />
              )}
            />

            <Textarea
              label="Biography"
              rows={5}
              maxLength={2000}
              placeholder="Share your clinical background and focus areas..."
              error={errors.bio?.message}
              {...register("bio")}
            />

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
